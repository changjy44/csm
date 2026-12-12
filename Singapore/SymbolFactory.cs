using System;
using System.Drawing;
using Esri.ArcGISRuntime.Symbology;

namespace Singapore;

internal sealed class SymbolFactory(GraphicStyles? styles)
{
    private readonly BasicStyles? basic = styles?.BasicStyles;
    private readonly SymbolStyles? preset = styles?.SymbolStyles;
    private FillStyle? FillData => basic?.BasicFillStyles;
    private LineStyle? LineData => basic?.BasicLineStyles;
    public bool HasText => !string.IsNullOrWhiteSpace(basic?.Text);

    // ArcObjects stores Windows RGB with red in the low byte. The high byte is not opacity.
    private static Color Decode(int? code, Color fallback) => code is int rgb
        ? Color.FromArgb(rgb & 255, (rgb >> 8) & 255, (rgb >> 16) & 255)
        : fallback;

    private static double Dips(double? points, double fallback) =>
        points is > 0 ? points.Value * 96 / 72 : fallback;

    private bool Named(string name) => string.Equals(preset?.Name, name, StringComparison.OrdinalIgnoreCase);

    public Symbol Point()
    {
        var angle = -(FillData?.Angle ?? 0);
        if (HasText)
        {
            var text = new TextSymbol(basic!.Text!, Decode(FillData?.ColorCode, Color.Black),
                Dips(FillData?.Size, 16), HorizontalAlignment.Center, VerticalAlignment.Middle)
            { Angle = angle, HaloColor = Color.FromArgb(210, Color.White), HaloWidth = 1.5 };
            if (Named("Country 1")) text.FontFamily = "Times New Roman";
            return text;
        }

        var shape = Named("Square 2") ? SimpleMarkerSymbolStyle.Square :
            Parse(FillData?.Style, SimpleMarkerSymbolStyle.Circle);
        return new SimpleMarkerSymbol(shape, Decode(FillData?.ColorCode, Color.Crimson),
            Dips(FillData?.Size, 14))
        {
            Angle = angle,
            Outline = LineData != null ? Stroke(Color.Black, 1) :
                basic == null ? new SimpleLineSymbol(SimpleLineSymbolStyle.Solid, Color.White, 2) : null
        };
    }

    private static T Parse<T>(string? value, T fallback) where T : struct, Enum =>
        Enum.TryParse<T>(value, true, out var result) && Enum.IsDefined(result) ? result : fallback;

    private SimpleLineSymbol Stroke(Color fallback, double width) =>
        new(Parse(LineData?.Style, SimpleLineSymbolStyle.Solid),
            Decode(LineData?.ColorCode, fallback), Dips(LineData?.Width, width));

    public SimpleLineSymbol Line()
    {
        var line = Stroke(Color.DarkViolet, 4);
        if (Named("Arrow at End") || preset?.Category == "ArrowEnd")
        {
            line.MarkerStyle = SimpleLineSymbolMarkerStyle.Arrow;
            line.MarkerPlacement = SimpleLineSymbolMarkerPlacement.End;
        }
        return line;
    }

    public SimpleFillSymbol Fill()
    {
        var pattern = Named("Hollow") ? SimpleFillSymbolStyle.Null :
            Named("10% Crosshatch") ? SimpleFillSymbolStyle.Cross :
            Parse(FillData?.Style, SimpleFillSymbolStyle.Solid);
        return new SimpleFillSymbol(pattern, Decode(FillData?.ColorCode, Color.FromArgb(85, 0, 155, 210)),
            Stroke(Color.FromArgb(0, 90, 145), 3));
    }
}

