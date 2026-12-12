using DevExpress.Mvvm;
using Esri.ArcGISRuntime.UI;
using Esri.ArcGISRuntime.UI.Controls;

namespace Singapore;

public sealed class AnnotationViewModel : ViewModelBase
{
    private enum Mode { Idle, Point, EnterText, PlaceText }
    private Mode mode;
    private string label = "";

    internal GraphicsOverlay Overlay { get; } = new() { Id = "Annotations" };
    public bool Active => mode != Mode.Idle;
    public bool Editing => mode == Mode.EnterText;
    public string Instruction => mode switch
    {
        Mode.Point => "Click the map to add a point.",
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
    public DelegateCommand AddTextCommand { get; }
    public DelegateCommand ConfirmCommand { get; }
    public DelegateCommand CancelCommand { get; }
    public DelegateCommand<GeoViewInputEventArgs> TapCommand { get; }

    public AnnotationViewModel()
    {
        AddPointCommand = new DelegateCommand(() => ChangeMode(Mode.Point));
        AddTextCommand = new DelegateCommand(() => ChangeMode(Mode.EnterText));
        ConfirmCommand = new DelegateCommand(() => ChangeMode(Mode.PlaceText),
            () => Editing && !string.IsNullOrWhiteSpace(Label), false);
        CancelCommand = new DelegateCommand(() => ChangeMode(Mode.Idle));
        TapCommand = new DelegateCommand<GeoViewInputEventArgs>(Place);
    }

    private void ChangeMode(Mode next)
    {
        mode = next;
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
