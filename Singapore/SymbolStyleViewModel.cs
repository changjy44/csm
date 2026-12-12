using System;
using System.Drawing;
using DevExpress.Mvvm;

namespace Singapore;

public abstract class SymbolStyleViewModel : BindableBase
{
    protected abstract double SizeInDips { get; set; }
    protected abstract Color SymbolColor { get; set; }
    public double Size
    {
        // Hide floating-point noise from Runtime when the graphic is reselected.
        get => Math.Round(SizeInDips / SymbolFactory.DipsPerPoint, 4);
        set
        {
            if (!double.IsFinite(value) || value <= 0 || Size == value) return;
            SizeInDips = value * SymbolFactory.DipsPerPoint;
            RaisePropertyChanged(nameof(Size));
        }
    }

    public int Red { get => SymbolColor.R; set => SetColor(value, Green, Blue); }
    public int Green { get => SymbolColor.G; set => SetColor(Red, value, Blue); }
    public int Blue { get => SymbolColor.B; set => SetColor(Red, Green, value); }
    public string Swatch => $"#{Red:X2}{Green:X2}{Blue:X2}";

    private void SetColor(int red, int green, int blue)
    {
        if (red is < 0 or > 255 || green is < 0 or > 255 || blue is < 0 or > 255) return;
        var color = Color.FromArgb(SymbolColor.A, red, green, blue);
        if (SymbolColor.ToArgb() == color.ToArgb()) return;
        SymbolColor = color;
        RaisePropertyChanged(nameof(Red));
        RaisePropertyChanged(nameof(Green));
        RaisePropertyChanged(nameof(Blue));
        RaisePropertyChanged(nameof(Swatch));
    }
}

