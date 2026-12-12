using System.Drawing;
using Esri.ArcGISRuntime.Geometry;
using Esri.ArcGISRuntime.Symbology;
using Esri.ArcGISRuntime.UI;

namespace Singapore;

internal interface IVertexDraft
{
    void Add(MapPoint point);
    void Preview(MapPoint? point);
    bool TryFinish();
    void Clear();
}

internal sealed class PolylineDraft(GraphicsOverlay overlay) : IVertexDraft
{
    private PolylineBuilder? builder;
    private MapPoint? last;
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
        if (last != null && SameLocation(last, point)) return;
        bool first = last == null;
        builder ??= new PolylineBuilder(point.SpatialReference);
        builder.AddPoint(point);
        last = point;
        anchor.Geometry = point;
        preview.Geometry = null;
        if (first)
        {
            overlay.Graphics.Add(anchor);
            overlay.Graphics.Add(preview);
            return;
        }

        var path = builder.ToGeometry();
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
        if (last == null) return;
        preview.Geometry = point == null || SameLocation(last, point)
            ? null : new Polyline(new[] { last, point });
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
        if (last == null) return;
        overlay.Graphics.Remove(anchor);
        overlay.Graphics.Remove(preview);
        if (line != null) overlay.Graphics.Remove(line);
        line = null;
        last = null;
        builder = null;
    }
}
