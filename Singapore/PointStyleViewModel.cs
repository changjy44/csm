using System;
using System.Drawing;
using DevExpress.Mvvm;
using Esri.ArcGISRuntime.Symbology;

namespace Singapore;

public sealed class PointStyleViewModel(SimpleMarkerSymbol marker) : BindableBase
{
    public SimpleMarkerSymbolStyle[] Shapes { get; } = Enum.GetValues<SimpleMarkerSymbolStyle>();

    public SimpleMarkerSymbolStyle Shape
    {
        get => marker.Style;
        set
        {
            if (marker.Style == value) return;
            marker.Style = value;
            RaisePropertyChanged(nameof(Shape));
        }
    }

    public double Size
    {
        // Hide floating-point noise from Runtime when the marker is reselected.
        get => Math.Round(marker.Size / SymbolFactory.DipsPerPoint, 4);
        set
        {
            if (!double.IsFinite(value) || value <= 0 || Size == value) return;
            marker.Size = value * SymbolFactory.DipsPerPoint;
            RaisePropertyChanged(nameof(Size));
        }
    }

    public int Red { get => marker.Color.R; set => SetColor(value, Green, Blue); }
    public int Green { get => marker.Color.G; set => SetColor(Red, value, Blue); }
    public int Blue { get => marker.Color.B; set => SetColor(Red, Green, value); }
    public string Swatch => $"#{Red:X2}{Green:X2}{Blue:X2}";

    private void SetColor(int red, int green, int blue)
    {
        if (red is < 0 or > 255 || green is < 0 or > 255 || blue is < 0 or > 255) return;
        var color = Color.FromArgb(marker.Color.A, red, green, blue);
        if (marker.Color.ToArgb() == color.ToArgb()) return;
        marker.Color = color;
        RaisePropertyChanged(nameof(Red));
        RaisePropertyChanged(nameof(Green));
        RaisePropertyChanged(nameof(Blue));
        RaisePropertyChanged(nameof(Swatch));
    }
}
