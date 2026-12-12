using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using DevExpress.Mvvm.UI.Interactivity;
using Esri.ArcGISRuntime.UI.Controls;

namespace Singapore;

public sealed class SelectionBehavior : Behavior<MapView>
{
    public static readonly DependencyProperty SelectionProperty = DependencyProperty.Register(
        nameof(Selection), typeof(GraphicSelection), typeof(SelectionBehavior),
        new PropertyMetadata(null, (sender, _) => ((SelectionBehavior)sender).Reset()));

    public GraphicSelection? Selection
    {
        get => (GraphicSelection?)GetValue(SelectionProperty);
        set => SetValue(SelectionProperty, value);
    }

    private int request;
    private bool pressed;
    private bool identified;
    private bool dragging;
    private Point start;
    private Point latest;

    protected override void OnAttached()
    {
        base.OnAttached();
        AssociatedObject.PreviewMouseDown += OnDown;
        AssociatedObject.PreviewMouseMove += OnMove;
        AssociatedObject.PreviewMouseUp += OnUp;
        AssociatedObject.LostMouseCapture += OnLostCapture;
        AssociatedObject.MouseLeave += OnLeave;
    }

    protected override void OnDetaching()
    {
        Reset();
        AssociatedObject.PreviewMouseDown -= OnDown;
        AssociatedObject.PreviewMouseMove -= OnMove;
        AssociatedObject.PreviewMouseUp -= OnUp;
        AssociatedObject.LostMouseCapture -= OnLostCapture;
        AssociatedObject.MouseLeave -= OnLeave;
        base.OnDetaching();
    }

    private async void OnDown(object sender, MouseButtonEventArgs e)
    {
        if (Selection == null || e.ChangedButton != MouseButton.Left) return;
        e.Handled = true;
        await BeginAsync(e.GetPosition(AssociatedObject));
    }

    internal async Task BeginAsync(Point position)
    {
        Reset();
        if (Selection is not { } selection || AssociatedObject.ScreenToLocation(position) is not { } down)
            return;

        int id = request;
        start = latest = position;
        pressed = true;
        AssociatedObject.CaptureMouse();
        try
        {
            var hits = await AssociatedObject.IdentifyGraphicsOverlaysAsync(position, 6, false, 1);
            // Ignore results from a previous click or a tool that has since been closed.
            if (id != request) return;
            selection.Select(hits.SelectMany(hit => hit.Graphics).FirstOrDefault(), down);
            identified = true;
            // A quick drag can finish before ArcGIS returns the hit.
            Update(latest);
        }
        catch (Exception error)
        {
            if (id != request) return;
            Reset();
            System.Diagnostics.Trace.TraceError(error.ToString());
        }
    }

    private void OnMove(object sender, MouseEventArgs e)
    {
        if (!pressed) return;
        if (e.LeftButton != MouseButtonState.Pressed) { Reset(); return; }
        e.Handled = true;
        Update(e.GetPosition(AssociatedObject));
    }

    internal void Update(Point position)
    {
        latest = position;
        dragging |= Math.Abs(position.X - start.X) >= SystemParameters.MinimumHorizontalDragDistance
                 || Math.Abs(position.Y - start.Y) >= SystemParameters.MinimumVerticalDragDistance;
        if (identified && dragging && AssociatedObject.ScreenToLocation(position) is { } location)
            Selection?.Move(location);
    }

    private void OnUp(object sender, MouseButtonEventArgs e)
    {
        if (!pressed || e.ChangedButton != MouseButton.Left) return;
        e.Handled = true;
        End(e.GetPosition(AssociatedObject));
    }

    internal void End(Point position)
    {
        Update(position);
        Release();
    }

    private void Release()
    {
        if (!pressed) return;
        pressed = false;
        if (AssociatedObject.IsMouseCaptured) AssociatedObject.ReleaseMouseCapture();
    }

    private void Reset()
    {
        request++;
        identified = dragging = false;
        Release();
    }

    private void OnLostCapture(object sender, MouseEventArgs e)
    {
        if (pressed && !AssociatedObject.IsMouseCaptured) Reset();
    }

    private void OnLeave(object sender, MouseEventArgs e)
    {
        if (pressed && !AssociatedObject.IsMouseCaptured) Reset();
    }
}
