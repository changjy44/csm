using System;
using System.Drawing;
using System.Linq;
using Esri.ArcGISRuntime.Geometry;
using Esri.ArcGISRuntime.Symbology;
using Esri.ArcGISRuntime.UI;

namespace Singapore;

internal static class GraphicFactory
{
    public static Graphic Create(StoreGeometry source)
    {
        var sr = SpatialReference.Create(source.Wkid);
        MapPoint Point(XY p) => new(p.X, p.Y, sr);
        Segment ConvertSegment(StoreSegment segment) => segment switch
        {
            Straight s => new LineSegment(Point(s.From), Point(s.To), sr),
            Bezier b => new CubicBezierSegment(Point(b.From), Point(b.Control1),
                Point(b.Control2), Point(b.To), sr),
            FullEllipse e => Ellipse(e, Point(e.Center)),
            _ => throw new NotSupportedException()
        };
        Part PartOf(StoreSegment[] segments) => new(segments.Select(ConvertSegment), sr);

        return source switch
        {
            StorePoint p => new Graphic(Point(p.Position),
                new SimpleMarkerSymbol(SimpleMarkerSymbolStyle.Circle, Color.Crimson, 14)
                { Outline = Stroke(Color.White, 2) }) { ZIndex = 2 },
            StorePolyline l => new Graphic(new Polyline(l.Paths.Select(PartOf), sr),
                Stroke(Color.DarkViolet, 4)) { ZIndex = 1 },
            StorePolygon p => new Graphic(new Polygon(p.Rings.Select(PartOf), sr),
                new SimpleFillSymbol(SimpleFillSymbolStyle.Solid, Color.FromArgb(85, 0, 155, 210),
                    Stroke(Color.FromArgb(0, 90, 145), 3))),
            _ => throw new NotSupportedException()
        };
    }

    private static SimpleLineSymbol Stroke(Color color, double width) =>
        new(SimpleLineSymbolStyle.Solid, color, width);

    private static EllipticArcSegment Ellipse(FullEllipse e, MapPoint center)
    {
        // Undo rotation and minor-axis scaling to recover the parametric start angle and radius.
        double dx = e.Start.X - e.Center.X, dy = e.Start.Y - e.Center.Y;
        var (sin, cos) = Math.SinCos(e.Rotation);
        double x = dx * cos + dy * sin, y = (dy * cos - dx * sin) / e.Ratio;
        return new EllipticArcSegment(center, e.Rotation, Math.Sqrt(x * x + y * y),
            e.Ratio, Math.Atan2(y, x), e.CounterClockwise ? Math.Tau : -Math.Tau,
            center.SpatialReference);
    }
}
