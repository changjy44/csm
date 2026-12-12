using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Esri.ArcGISRuntime.Geometry;
using Esri.ArcGISRuntime.Symbology;
using Esri.ArcGISRuntime.UI;

namespace Singapore;

internal sealed class PolygonDraft(GraphicsOverlay overlay) : IVertexDraft
{
    private readonly List<MapPoint> vertices = new();
    private readonly PolylineDraft edges = new(overlay);
    private readonly Graphic area = new() { Symbol = Fill(SimpleLineSymbolStyle.Dash) };

    private static SimpleFillSymbol Fill(SimpleLineSymbolStyle style) =>
        new(SimpleFillSymbolStyle.Solid, Color.FromArgb(50, Color.Gold),
            new SimpleLineSymbol(style, Color.Gold, 3));

    public void Add(MapPoint point)
    {
        if (vertices.Count > 0 && SamePoint(vertices[^1], point)) return;
        if (vertices.Count == 0) overlay.Graphics.Add(area);
        vertices.Add(point);
        edges.Add(point);
        Preview(null);
    }

    public void Preview(MapPoint? point)
    {
        if (vertices.Count < 2)
        {
            edges.Preview(point);
            return;
        }

        // ArcGIS closes the ring. Only the preview includes the pointer position.
        if (point != null && !SamePoint(vertices[^1], point) && !SamePoint(vertices[0], point))
            area.Geometry = new Polygon(vertices.Append(point));
        else
            area.Geometry = vertices.Count >= 3 ? new Polygon(vertices) : null;
    }

    private static bool SamePoint(MapPoint a, MapPoint b) => a.X == b.X && a.Y == b.Y;

    public bool TryFinish()
    {
        if (vertices.Count < 3) return false;
        var polygon = GeometryEngine.Simplify(new Polygon(vertices));
        if (polygon.IsEmpty || GeometryEngine.Area(polygon) == 0) return false;
        overlay.Graphics.Add(new Graphic(polygon, Fill(SimpleLineSymbolStyle.Solid)));
        return true;
    }

    public void Clear()
    {
        if (vertices.Count == 0) return;
        edges.Clear();
        overlay.Graphics.Remove(area);
        area.Geometry = null;
        vertices.Clear();
    }
}
