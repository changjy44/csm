using DevExpress.Mvvm;
using Esri.ArcGISRuntime.Geometry;
using Esri.ArcGISRuntime.UI;
using Esri.ArcGISRuntime.UI.Controls;

namespace Singapore;

public sealed class AnnotationViewModel : ViewModelBase
{
    private enum Mode { Idle, Point, EnterText, PlaceText, Polyline, Freehand, Circle, Polygon, Select }
    private Mode mode;
    private string label = "";

    internal GraphicsOverlay Overlay { get; } = new() { Id = "Annotations" };
    public GraphicSelection? Selection { get; private set; }
    private readonly PolylineDraft line;
    private readonly PolygonDraft polygon;
    internal IVertexDraft Draft => mode == Mode.Polygon ? polygon : line;
    internal CircleDraft Circle { get; }
    internal bool DrawingCircle => mode == Mode.Circle;
    public bool Drawing => mode is Mode.Polyline or Mode.Polygon;
    public bool Freehand => mode == Mode.Freehand;
    public bool Active => mode != Mode.Idle;
    public bool Editing => mode == Mode.EnterText;
    public string Instruction => mode switch
    {
        Mode.Point => "Click the map to add a point.",
        Mode.Select => "Click a graphic to highlight it. Drag to move it. Press Esc to exit.",
        Mode.Circle when Circle.HasCenter => "Move to set the radius. Click to finish or press Esc to discard.",
        Mode.Circle => "Click the map to set the center. Press Esc to cancel.",
        Mode.Freehand => "Hold the left mouse button and drag to draw. Release to finish or press Esc to discard.",
        Mode.Polyline => "Left-click to add vertices. Right-click to finish. Press Esc to discard.",
        Mode.Polygon => "Left-click to add at least three vertices. Right-click to close the polygon. Press Esc to discard.",
        Mode.EnterText => "What text should appear on the map?",
        Mode.PlaceText => $"Click the map to place \"{Label}\".",
        _ => ""
    };

    public string Label
    {
        get => label;
        set
        {
            if (SetProperty(ref label, value, nameof(Label)))
                ConfirmCommand.RaiseCanExecuteChanged();
        }
    }

    public DelegateCommand AddPointCommand { get; }
    public DelegateCommand AddPolylineCommand { get; }
    public DelegateCommand FreehandCommand { get; }
    public DelegateCommand CircleCommand { get; }
    public DelegateCommand PolygonCommand { get; }
    public DelegateCommand SelectCommand { get; }
    public DelegateCommand AddTextCommand { get; }
    public DelegateCommand ConfirmCommand { get; }
    public DelegateCommand CancelCommand { get; }
    public DelegateCommand<GeoViewInputEventArgs> TapCommand { get; }

    public AnnotationViewModel()
    {
        line = new PolylineDraft(Overlay);
        polygon = new PolygonDraft(Overlay);
        SelectCommand = new DelegateCommand(() => ChangeMode(Mode.Select));
        PolygonCommand = new DelegateCommand(() => ChangeMode(Mode.Polygon));
        Circle = new CircleDraft(Overlay);
        CircleCommand = new DelegateCommand(() => ChangeMode(Mode.Circle));
        AddPolylineCommand = new DelegateCommand(() => ChangeMode(Mode.Polyline));
        FreehandCommand = new DelegateCommand(() => ChangeMode(Mode.Freehand));
        AddPointCommand = new DelegateCommand(() => ChangeMode(Mode.Point));
        AddTextCommand = new DelegateCommand(() => ChangeMode(Mode.EnterText));
        ConfirmCommand = new DelegateCommand(() => ChangeMode(Mode.PlaceText),
            () => Editing && !string.IsNullOrWhiteSpace(Label), false);
        CancelCommand = new DelegateCommand(() => ChangeMode(Mode.Idle));
        TapCommand = new DelegateCommand<GeoViewInputEventArgs>(Place);
    }

    internal void FinishPath()
    {
        if (!Drawing && !Freehand) return;
        if (!Draft.TryFinish() && Drawing) return;
        ChangeMode(Mode.Idle);
    }

    internal void ClickCircle(MapPoint point)
    {
        if (!DrawingCircle) return;
        if (Circle.Click(point)) ChangeMode(Mode.Idle);
        else RaisePropertyChanged(nameof(Instruction));
    }

    private void ChangeMode(Mode next)
    {
        if (Selection != null || next == Mode.Select)
        {
            Selection?.Clear();
            Selection = next == Mode.Select ? new GraphicSelection() : null;
            RaisePropertyChanged(nameof(Selection));
        }
        if (DrawingCircle) Circle.Clear();
        if (Drawing || Freehand) Draft.Clear();
        mode = next;
        RaisePropertyChanged(nameof(Drawing));
        RaisePropertyChanged(nameof(Freehand));
        if (next != Mode.PlaceText) Label = "";
        RaisePropertyChanged(nameof(Active));
        RaisePropertyChanged(nameof(Editing));
        RaisePropertyChanged(nameof(Instruction));
        ConfirmCommand.RaiseCanExecuteChanged();
    }

    private void Place(GeoViewInputEventArgs input)
    {
        if (mode is not (Mode.Point or Mode.PlaceText) || input.Location is not { } location)
            return;

        var styles = mode == Mode.PlaceText
            ? new GraphicStyles(new BasicStyles(null, null, Label.Trim(), 9), null)
            : null;
        var symbol = new SymbolFactory(styles).Point();
        Overlay.Graphics.Add(new Graphic(location, symbol) { ZIndex = mode == Mode.PlaceText ? 1 : 0 });
        input.Handled = true;
        ChangeMode(Mode.Idle);
    }
}
