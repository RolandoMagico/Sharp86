using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class Ellipse
{
    public static bool Call(uint hdc, int left, int top, int right, int bottom)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        var p0 = dc.LpToDp(left, top);
        var p1 = dc.LpToDp(right, bottom);
        var pts = BuildEllipsePoints(p0.X, p0.Y, p1.X, p1.Y);
        if (dc.PathOpen) { RecordPathPolyline(dc, pts, closed: true, moveFirst: true); return true; }
        FillPolygonDevice(dc, [pts], WINDING);
        DrawPolygonOutlineDevice(dc, pts);
        return true;
    }
}
