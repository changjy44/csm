using System;
using System.Drawing;
using Esri.ArcGISRuntime.Symbology;

namespace Singapore;

public sealed class TextStyleViewModel(TextSymbol symbol) : SymbolStyleViewModel
{
    public string[] Fonts { get; } = ["Arial", "Times New Roman"];

    public string Font
    {
        get => symbol.FontFamily;
        set
        {
            if (value is not ("Arial" or "Times New Roman") || value == Font) return;
            symbol.FontFamily = value;
            RaisePropertyChanged(nameof(Font));
        }
    }

    public string Text
    {
        get => symbol.Text;
        set
        {
            // Keep the last visible label selectable while its replacement is being typed.
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Enter a label.");
            if (value == Text) return;
            symbol.Text = value;
            RaisePropertyChanged(nameof(Text));
        }
    }

    protected override double SizeInDips { get => symbol.Size; set => symbol.Size = value; }
    protected override Color SymbolColor { get => symbol.Color; set => symbol.Color = value; }
}
