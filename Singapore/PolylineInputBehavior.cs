using System.Windows;
using System.Windows.Input;
using DevExpress.Mvvm.UI.Interactivity;
using Esri.ArcGISRuntime.UI.Controls;

namespace Singapore;

// Translate WPF mouse positions into map coordinates before ArcGIS handles navigation.
public sealed class PolylineInputBehavior : Behavior<MapView>
{
    private bool tracing;
    private Window? host;
    private Point previous;

    public static readonly DependencyProperty FreehandProperty = DependencyProperty.Register(
        nameof(Freehand), typeof(bool), typeof(PolylineInputBehavior),
        new PropertyMetadata(false, (sender, args) =>
        {
            if (!(bool)args.NewValue) ((PolylineInputBehavior)sender).ReleaseStroke();
        }));

    public bool Freehand
    {
        get => (bool)GetValue(FreehandProperty);
        set => SetValue(FreehandProperty, value);
    }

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
        AssociatedObject.PreviewMouseUp += OnUp;
        AssociatedObject.LostMouseCapture += OnLostCapture;
        AssociatedObject.PreviewMouseMove += OnMove;
        AssociatedObject.MouseLeave += OnLeave;
    }

    protected override void OnDetaching()
    {
        ReleaseStroke();
        AssociatedObject.PreviewMouseDown -= OnDown;
        AssociatedObject.PreviewMouseUp -= OnUp;
        AssociatedObject.LostMouseCapture -= OnLostCapture;
        AssociatedObject.PreviewMouseMove -= OnMove;
        AssociatedObject.MouseLeave -= OnLeave;
        base.OnDetaching();
    }

    private void OnDown(object sender, MouseButtonEventArgs e)
    {
        if (Annotations is { DrawingCircle: true } circle && e.ChangedButton == MouseButton.Left)
        {
            e.Handled = true;
            if (AssociatedObject.ScreenToLocation(e.GetPosition(AssociatedObject)) is { } point)
                circle.ClickCircle(point);
            return;
        }
        if (Freehand && e.ChangedButton == MouseButton.Left)
        {
            e.Handled = true;
            BeginStroke(e.GetPosition(AssociatedObject));
            return;
        }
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
        if (Annotations is { DrawingCircle: true, Circle.HasCenter: true } circle)
        {
            circle.Circle.Preview(AssociatedObject.ScreenToLocation(e.GetPosition(AssociatedObject)));
            return;
        }
        if (tracing && e.LeftButton == MouseButtonState.Pressed)
        {
            e.Handled = true;
            var position = e.GetPosition(AssociatedObject);
            if ((position - previous).LengthSquared >= 1)
                Append(position);
            return;
        }
        if (Annotations is { Drawing: true } model)
            model.Draft.Preview(AssociatedObject.ScreenToLocation(e.GetPosition(AssociatedObject)));
    }

    private void BeginStroke(Point position)
    {
        if (Annotations is not { Freehand: true } tool || tracing) return;
        if (AssociatedObject.ScreenToLocation(position) is not { } start) return;
        host = Window.GetWindow(AssociatedObject);
        if (host != null)
        {
            host.Deactivated += CancelStroke;
            host.PreviewMouseUp += OnUp;
        }
        AssociatedObject.CaptureMouse();
        tracing = true;
        previous = position;
        tool.Draft.Add(start);
    }

    private void Append(Point position)
    {
        if (!tracing || Annotations is not { Freehand: true } model) return;
        if (!new Rect(AssociatedObject.RenderSize).Contains(position)) return;
        if (AssociatedObject.ScreenToLocation(position) is not { } point) return;
        model.Draft.Add(point);
        previous = position;
    }

    private void OnUp(object sender, MouseButtonEventArgs e)
    {
        if (!tracing || e.ChangedButton != MouseButton.Left) return;
        e.Handled = true;
        Append(e.GetPosition(AssociatedObject));
        ReleaseStroke();
        Annotations?.FinishPolyline();
    }

    private void ReleaseStroke()
    {
        if (!tracing) return;
        tracing = false;
        if (host != null)
        {
            host.Deactivated -= CancelStroke;
            host.PreviewMouseUp -= OnUp;
            host = null;
        }
        if (AssociatedObject.IsMouseCaptured) AssociatedObject.ReleaseMouseCapture();
    }

    private void CancelStroke(object? sender, System.EventArgs e)
    {
        ReleaseStroke();
        Annotations?.CancelCommand.Execute(null);
    }

    private void OnLostCapture(object sender, MouseEventArgs e)
    {
        if (!tracing || AssociatedObject.IsMouseCaptured) return;
        CancelStroke(sender, e);
    }

    private void OnLeave(object sender, MouseEventArgs e)
    {
        if (tracing && !AssociatedObject.IsMouseCaptured) CancelStroke(sender, e);
        if (Annotations is { Drawing: true } model) model.Draft.Preview(null);
    }
}
