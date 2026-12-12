using System.Collections.Generic;
using System.Drawing;
using Esri.ArcGISRuntime.Geometry;
using Esri.ArcGISRuntime.Symbology;
using Esri.ArcGISRuntime.UI;

namespace Singapore;

internal sealed class PolylineDraft(GraphicsOverlay overlay)
{
    private readonly List<MapPoint> vertices = new();
    private readonly Graphic anchor = new()
    {
        Symbol = new SimpleMarkerSymbol(SimpleMarkerSymbolStyle.Circle, Color.White, 8),
        ZIndex = 4
    };
    private readonly Graphic preview = new()
    {
        Symbol = new SimpleLineSymbol(SimpleLineSymbolStyle.Dash, Color.Gold, 3),
        ZIndex = 3
    };
    private Graphic? line;

    public void Add(MapPoint point)
    {
        if (vertices.Count > 0 && SameLocation(vertices[^1], point)) return;
        vertices.Add(point);
        anchor.Geometry = point;
        preview.Geometry = null;
        if (vertices.Count == 1)
        {
            overlay.Graphics.Add(anchor);
            overlay.Graphics.Add(preview);
            return;
        }

        var path = new Polyline(vertices);
        if (line == null)
        {
            line = new Graphic(path, new SimpleLineSymbol(SimpleLineSymbolStyle.Solid, Color.Gold, 3));
            overlay.Graphics.Add(line);
        }
        else line.Geometry = path;
    }

    // Mouse movement updates only the temporary segment, never the committed vertices.
    public void Preview(MapPoint? point)
    {
        if (vertices.Count == 0) return;
        preview.Geometry = point == null || SameLocation(vertices[^1], point)
            ? null : new Polyline(new[] { vertices[^1], point });
    }

    private static bool SameLocation(MapPoint a, MapPoint b) => a.X == b.X && a.Y == b.Y;

    public bool TryFinish()
    {
        if (line == null) return false;
        // Release ownership so Clear leaves the finished graphic on the map.
        line = null;
        return true;
    }

    public void Clear()
    {
        if (vertices.Count == 0) return;
        overlay.Graphics.Remove(anchor);
        overlay.Graphics.Remove(preview);
        if (line != null) overlay.Graphics.Remove(line);
        line = null;
        vertices.Clear();
    }
}
