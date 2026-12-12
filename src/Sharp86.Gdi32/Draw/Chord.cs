using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class Chord
{
    public static bool Call(uint hdc, int x1, int y1, int x2, int y2, int x3, int y3, int x4, int y4)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        var p0 = dc.LpToDp(x1, y1);
        var p1 = dc.LpToDp(x2, y2);
        var ps = dc.LpToDp(x3, y3);
        var pe = dc.LpToDp(x4, y4);
        var pts = BuildArcPoints(p0.X, p0.Y, p1.X, p1.Y, ps.X, ps.Y, pe.X, pe.Y, dc.S.ArcDirection == AD_COUNTERCLOCKWISE);
        if (dc.PathOpen) { RecordPathPolyline(dc, pts, closed: true, moveFirst: true); return true; }
        FillPolygonDevice(dc, [pts], WINDING);
        DrawPolygonOutlineDevice(dc, pts);
        return true;
    }
}
