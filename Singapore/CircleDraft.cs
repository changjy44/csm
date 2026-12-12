using System;
using System.Drawing;
using Esri.ArcGISRuntime.Geometry;
using Esri.ArcGISRuntime.Symbology;
using Esri.ArcGISRuntime.UI;

namespace Singapore;

internal sealed class CircleDraft(GraphicsOverlay overlay)
{
    private MapPoint? center;
    private Graphic? anchor;
    private Graphic? preview;
    private readonly Graphic radiusLine = new()
    {
        Symbol = new SimpleLineSymbol(SimpleLineSymbolStyle.Dash, Color.Gold, 2),
        ZIndex = 3
    };
    public bool HasCenter => center != null;

    public bool Click(MapPoint point)
    {
        if (center == null)
        {
            center = point;
            anchor = new Graphic(point, new SimpleMarkerSymbol(SimpleMarkerSymbolStyle.Circle,
                Color.White, 8) { Outline = new SimpleLineSymbol(SimpleLineSymbolStyle.Solid, Color.Gold, 2) })
                { ZIndex = 4 };
            overlay.Graphics.Add(anchor);
            overlay.Graphics.Add(radiusLine);
            return false;
        }

        // Use the actual click even if no mouse move occurred at that location.
        Preview(point);
        if (preview?.Geometry == null) return false;
        preview = null; // Keep the completed graphic when leaving drawing mode.
        return true;
    }

    public void Preview(MapPoint? edge)
    {
        if (center == null || edge == null) return;
        double radius = double.Hypot(edge.X - center.X, edge.Y - center.Y);
        if (radius == 0)
        {
            if (preview != null) preview.Geometry = null;
            radiusLine.Geometry = null;
            return;
        }

        var sr = center.SpatialReference;
        var arc = new EllipticArcSegment(center, 0, radius, 1, 0, -Math.Tau, sr);
        var circle = new Polygon(new[] { new Part(new[] { arc }, sr) }, sr);
        if (preview == null)
        {
            preview = new Graphic(circle, new SimpleFillSymbol(SimpleFillSymbolStyle.Solid,
                Color.FromArgb(40, Color.Gold), new SimpleLineSymbol(SimpleLineSymbolStyle.Solid, Color.Gold, 3)));
            overlay.Graphics.Add(preview);
        }
        else preview.Geometry = circle;
        radiusLine.Geometry = new Polyline(new[] { center, edge });
    }

    public void Clear()
    {
        if (anchor != null)
        {
            overlay.Graphics.Remove(anchor);
            overlay.Graphics.Remove(radiusLine);
        }
        radiusLine.Geometry = null;
        if (preview != null) overlay.Graphics.Remove(preview);
        center = null;
        anchor = preview = null;
    }
}
