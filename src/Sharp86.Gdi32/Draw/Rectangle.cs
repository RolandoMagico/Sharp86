using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class Rectangle
{
    public static bool Call(uint hdc, int left, int top, int right, int bottom)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        var p0 = dc.LpToDp(left, top);
        var p1 = dc.LpToDp(right, bottom);
        var r = new GdiRect(p0.X, p0.Y, p1.X, p1.Y).Normalized();
        if (r.IsEmpty) return true;
        GdiPoint[] pts = [new(r.Left, r.Top), new(r.Right - 1, r.Top), new(r.Right - 1, r.Bottom - 1), new(r.Left, r.Bottom - 1)];
        if (dc.PathOpen) { RecordPathPolyline(dc, pts, closed: true, moveFirst: true); return true; }
        FillRectDevice(dc, r);
        DrawPolygonOutlineDevice(dc, pts);
        return true;
    }
}
