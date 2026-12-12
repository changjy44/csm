using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Xml.Linq;

namespace Singapore;

internal static class StoreReader
{
    private static readonly JsonSerializerOptions StyleOptions = new() { PropertyNameCaseInsensitive = true };

    public static StoreItem[] Read(string path)
    {
        using var file = File.OpenRead(path);
        using var json = JsonDocument.Parse(file);
        return json.RootElement.GetProperty("DataElements").EnumerateArray()
            .Select(ParseRecord).ToArray();
    }

    private static StoreItem ParseRecord(JsonElement item, int index)
    {
        try
        {
            var xml = item.GetProperty("XmlSerialData").GetString();
            var root = XElement.Parse(xml ?? throw new InvalidDataException("Missing XML."));
            var sr = Child(root, "SpatialReference");
            int wkid = (int)(sr.Element("LatestWKID") ?? Child(sr, "WKID"));
            StoreGeometry geometry = root.Name.LocalName switch
            {
                "PointN" => new StorePoint(wkid, Position(root)),
                "PolygonN" => new StorePolygon(wkid, Parts(root, "Ring")),
                "PolylineN" => new StorePolyline(wkid, Parts(root, "Path")),
                _ => throw new NotSupportedException($"Unsupported geometry {root.Name}.")
            };
            var styles = item.TryGetProperty("GraphicStyles", out var value)
                ? value.Deserialize<GraphicStyles>(StyleOptions) : null;
            return new StoreItem(geometry, styles);
        }
        catch (Exception ex)
        {
            throw new InvalidDataException($"store.json record {index + 1}: {ex.Message}", ex);
        }
    }

    private static XElement Child(XElement node, string name) =>
        node.Element(name) ?? throw new InvalidDataException($"Missing {name} in {node.Name}.");

    private static XY Position(XElement node) => new((double)Child(node, "X"), (double)Child(node, "Y"));

    private static StoreSegment[][] Parts(XElement root, string name)
    {
        var parts = Child(root, name + "Array").Elements(name).Select(ParsePart).ToArray();
        if (parts.Length == 0 || parts.Any(p => p.Length == 0))
            throw new InvalidDataException($"Empty {name}.");
        return parts;
    }

    private static StoreSegment[] ParsePart(XElement part)
    {
        if (part.Element("PointArray") is { } vertices)
        {
            var points = vertices.Elements("Point").Select(Position).ToArray();
            return points.Zip(points.Skip(1), (a, b) => (StoreSegment)new Straight(a, b)).ToArray();
        }
        return Child(part, "SegmentArray").Elements("Segment").Select(ParseSegment).ToArray();
    }

    private static StoreSegment ParseSegment(XElement node)
    {
        XNamespace xsi = "http://www.w3.org/2001/XMLSchema-instance";
        var type = node.Attribute(xsi + "type")?.Value.Split(':')[^1];
        var from = Position(Child(node, "FromPoint"));
        var to = Position(Child(node, "ToPoint"));
        switch (type)
        {
            case "Line":
                return new Straight(from, to);
            case "BezierCurve":
                var controls = Child(node, "ControlPointArray").Elements("Point").Select(Position).ToArray();
                if ((int)Child(node, "Degree") != 3 || controls.Length != 2)
                    throw new InvalidDataException("Expected a cubic Bezier curve.");
                return new Bezier(from, controls[0], controls[1], to);
            case "CircularArc" when (bool?)node.Element("IsLine") == true:
                return new Straight(from, to);
            case "CircularArc":
            case "EllipticArc":
                if (from != to || (bool)Child(node, "IsMinor"))
                    throw new NotSupportedException("Only full circles and ellipses are supported.");
                return new FullEllipse(from, Position(Child(node, "CenterPoint")),
                    type == "CircularArc" ? 0 : (double)Child(node, "Rotation"),
                    type == "CircularArc" ? 1 : (double)Child(node, "MinorMajorRatio"),
                    (bool)Child(node, "IsCounterClockwise"));
            default:
                throw new NotSupportedException($"Unsupported segment {type}.");
        }
    }
}

