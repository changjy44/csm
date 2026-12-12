using Esri.ArcGISRuntime.Geometry;
using Esri.ArcGISRuntime.UI;

namespace Singapore;

public sealed class GraphicSelection
{
    private Graphic? selected;
    private Geometry? original;
    private MapPoint? origin;

    internal void Clear()
    {
        if (selected != null) selected.IsSelected = false;
        selected = null;
        original = null;
        origin = null;
    }

    internal void Select(Graphic? graphic, MapPoint down)
    {
        Clear();
        if (graphic?.Geometry is not { SpatialReference: { } sr } geometry) return;
        origin = (MapPoint)GeometryEngine.Project(down, sr);
        original = geometry;
        selected = graphic;
        selected.IsSelected = true;
    }

    internal void Move(MapPoint location)
    {
        if (selected == null || original == null || origin == null) return;
        // Always translate the original geometry to preserve the grab offset and avoid drift.
        var current = (MapPoint)GeometryEngine.Project(location, origin.SpatialReference!);
        selected.Geometry = GeometryEngine.Move(original, current.X - origin.X, current.Y - origin.Y);
    }
}
