using System;
using System.Drawing;

using Esri.ArcGISRuntime.Symbology;

namespace Singapore;

public sealed class PointStyleViewModel(SimpleMarkerSymbol marker) : SymbolStyleViewModel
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

    protected override double SizeInDips { get => marker.Size; set => marker.Size = value; }
    protected override Color SymbolColor { get => marker.Color; set => marker.Color = value; }
}
