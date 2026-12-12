using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class Pie
{
    public static bool Call(uint hdc, int left, int top, int right, int bottom, int xr1, int yr1, int xr2, int yr2)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        var p0 = dc.LpToDp(left, top);
        var p1 = dc.LpToDp(right, bottom);
        var ps = dc.LpToDp(xr1, yr1);
        var pe = dc.LpToDp(xr2, yr2);
        var arc = BuildArcPoints(p0.X, p0.Y, p1.X, p1.Y, ps.X, ps.Y, pe.X, pe.Y, dc.S.ArcDirection == AD_COUNTERCLOCKWISE);
        var center = new GdiPoint((p0.X + p1.X) / 2, (p0.Y + p1.Y) / 2);
        GdiPoint[] pts = [center, .. arc];
        if (dc.PathOpen) { RecordPathPolyline(dc, pts, closed: true, moveFirst: true); return true; }
        FillPolygonDevice(dc, [pts], WINDING);
        DrawPolygonOutlineDevice(dc, pts);
        return true;
    }
}
