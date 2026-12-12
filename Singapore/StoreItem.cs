namespace Singapore;

internal record StoreItem(StoreGeometry Geometry, GraphicStyles? Styles);
internal record GraphicStyles(BasicStyles? BasicStyles, SymbolStyles? SymbolStyles);
internal record BasicStyles(LineStyle? BasicLineStyles, FillStyle? BasicFillStyles, string? Text, int? Objectype);
internal record LineStyle(int? ColorCode, double? Width, string? Style);
internal record FillStyle(int? ColorCode, double? Size, string? Style, double Angle);
internal record SymbolStyles(int ID, string? Category, string? Name);
