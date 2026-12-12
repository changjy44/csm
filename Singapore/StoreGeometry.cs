namespace Singapore;

internal readonly record struct XY(double X, double Y);
internal abstract record StoreGeometry(int Wkid);
internal record StorePoint(int Wkid, XY Position) : StoreGeometry(Wkid);
internal record StorePolygon(int Wkid, StoreSegment[][] Rings) : StoreGeometry(Wkid);
internal record StorePolyline(int Wkid, StoreSegment[][] Paths) : StoreGeometry(Wkid);

internal abstract record StoreSegment(XY From, XY To);
internal record Straight(XY From, XY To) : StoreSegment(From, To);
internal record Bezier(XY From, XY Control1, XY Control2, XY To) : StoreSegment(From, To);
internal record FullEllipse(XY Start, XY Center, double Rotation, double Ratio, bool CounterClockwise)
    : StoreSegment(Start, Start);
