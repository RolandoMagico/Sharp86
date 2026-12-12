using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class RoundRect
{
    public static bool Call(uint hdc, int left, int top, int right, int bottom, int width, int height)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        var p0 = dc.LpToDp(left, top);
        var p1 = dc.LpToDp(right, bottom);
        var pts = BuildRoundRectPoints(p0.X, p0.Y, p1.X, p1.Y, width, height);
        if (pts.Length < 3) return true;
        if (dc.PathOpen) { RecordPathPolyline(dc, pts, closed: true, moveFirst: true); return true; }
        FillPolygonDevice(dc, [pts], WINDING);
        DrawPolygonOutlineDevice(dc, pts);
        return true;
    }
}
