using System.Windows;
using System.Windows.Input;
using DevExpress.Mvvm.UI.Interactivity;
using Esri.ArcGISRuntime.UI.Controls;

namespace Singapore;

// Translate WPF mouse positions into map coordinates before ArcGIS handles navigation.
public sealed class PolylineInputBehavior : Behavior<MapView>
{
    public static readonly DependencyProperty AnnotationsProperty = DependencyProperty.Register(
        nameof(Annotations), typeof(AnnotationViewModel), typeof(PolylineInputBehavior));

    public AnnotationViewModel? Annotations
    {
        get => (AnnotationViewModel?)GetValue(AnnotationsProperty);
        set => SetValue(AnnotationsProperty, value);
    }

    protected override void OnAttached()
    {
        base.OnAttached();
        AssociatedObject.PreviewMouseDown += OnDown;
        AssociatedObject.PreviewMouseMove += OnMove;
        AssociatedObject.MouseLeave += OnLeave;
    }

    protected override void OnDetaching()
    {
        AssociatedObject.PreviewMouseDown -= OnDown;
        AssociatedObject.PreviewMouseMove -= OnMove;
        AssociatedObject.MouseLeave -= OnLeave;
        base.OnDetaching();
    }

    private void OnDown(object sender, MouseButtonEventArgs e)
    {
        if (Annotations is not { Drawing: true } model) return;
        switch (e.ChangedButton)
        {
            case MouseButton.Left:
                e.Handled = true;
                if (AssociatedObject.ScreenToLocation(e.GetPosition(AssociatedObject)) is { } location)
                    model.Draft.Add(location);
                break;
            case MouseButton.Right:
                e.Handled = true;
                model.FinishPolyline();
                break;
        }
    }

    private void OnMove(object sender, MouseEventArgs e)
    {
        if (Annotations is { Drawing: true } model)
            model.Draft.Preview(AssociatedObject.ScreenToLocation(e.GetPosition(AssociatedObject)));
    }

    private void OnLeave(object sender, MouseEventArgs e)
    {
        if (Annotations is { Drawing: true } model) model.Draft.Preview(null);
    }
}
