using System;
using System.IO;
using System.Linq;
using Esri.ArcGISRuntime.Geometry;
using Esri.ArcGISRuntime.UI;
using System.Threading.Tasks;
using DevExpress.Mvvm;
using Esri.ArcGISRuntime.Mapping;

namespace Singapore;

public sealed class MapViewModel : ViewModelBase, IDisposable
{
    private MobileMapPackage? package;
    private bool disposed;
    private Map? map;
    private string status = "Opening offline map...";

    public Map? Map
    {
        get => map;
        private set => SetProperty(ref map, value, nameof(Map));
    }

    public string Status
    {
        get => status;
        private set => SetProperty(ref status, value, nameof(Status));
    }

    public AsyncCommand OpenCommand { get; }
    public DelegateCommand CloseCommand { get; }
    public DelegateCommand CleanupCommand { get; }
    public GraphicsOverlayCollection Overlays { get; } = new();
    public AnnotationViewModel Annotations { get; } = new();
    public DelegateCommand EscapeCommand { get; }

    public MapViewModel()
    {
        OpenCommand = new AsyncCommand(OpenAsync, () => !disposed && Map is null);
        CloseCommand = new DelegateCommand(() => GetService<ICurrentWindowService>().Close());
        CleanupCommand = new DelegateCommand(Dispose);
        EscapeCommand = new DelegateCommand(() =>
        {
            if (Annotations.Active) Annotations.CancelCommand.Execute(null);
            else CloseCommand.Execute(null);
        });
    }

    private async Task OpenAsync()
    {
        Status = "Opening offline map...";
        MobileMapPackage? candidate = null;
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Singapore.mmpk");
            if (!File.Exists(path))
                throw new FileNotFoundException($"Map package missing at {path}");

            candidate = await MobileMapPackage.OpenAsync(path);
            if (disposed) return;
            if (candidate.Maps.Count == 0)
                throw new InvalidDataException("This package contains no maps.");

            var first = candidate.Maps[0];
            await first.LoadAsync();
            if (disposed) return;

            Status = "Reading store.json...";
            var records = await Task.Run(() => StoreReader.Read(Path.Combine(AppContext.BaseDirectory, "store.json")));
            if (disposed) return;
            var overlay = new GraphicsOverlay { Id = "Store" };
            foreach (var record in records)
                overlay.Graphics.Add(GraphicFactory.Create(record));

            if (overlay.Graphics.Count > 0)
            {
                var sr = first.SpatialReference ?? throw new InvalidDataException("Missing map spatial reference.");
                var bounds = GeometryEngine.CombineExtents(overlay.Graphics.Select(g =>
                    GeometryEngine.Project(g.Geometry?.Extent ?? throw new InvalidDataException("Empty geometry."), sr)));
                first.InitialViewpoint = new Viewpoint(new Envelope(bounds.GetCenter(),
                    Math.Max(bounds.Width * 1.3, 1), Math.Max(bounds.Height * 1.3, 1)));
            }
            Overlays.Add(overlay);
            Overlays.Add(Annotations.Overlay);
            // Keep the package open while the view reads its layers.
            package = candidate;
            candidate = null;
            Map = first;
        }
        catch (Exception error)
        {
            Status = $"Could not load the map or graphics. {error.Message}";
        }
        finally
        {
            candidate?.Close();
        }
    }

    public void Dispose()
    {
        disposed = true;
        Annotations.CancelCommand.Execute(null);
        Map = null;
        Overlays.Clear();
        package?.Close();
        package = null;
    }
}
