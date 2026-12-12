using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class ArcTo
{
    public static bool Call(uint hdc, int left, int top, int right, int bottom, int xr1, int yr1, int xr2, int yr2)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        var p0 = dc.LpToDp(left, top);
        var p1 = dc.LpToDp(right, bottom);
        var ps = dc.LpToDp(xr1, yr1);
        var pe = dc.LpToDp(xr2, yr2);
        var pts = BuildArcPoints(p0.X, p0.Y, p1.X, p1.Y, ps.X, ps.Y, pe.X, pe.Y, dc.S.ArcDirection == AD_COUNTERCLOCKWISE);
        if (pts.Length > 0)
        {
            var cur = dc.LpToDp(dc.S.CurX, dc.S.CurY);
            if (dc.PathOpen)
            {
                if (dc.PathPoints.Count == 0)
                    dc.PathPoints.Add(new PathPoint { X = cur.X, Y = cur.Y, Type = PT_MOVETO });
                RecordPathPolyline(dc, pts, closed: false, moveFirst: false);
            }
            else
            {
                DrawLineDevice(dc, cur.X, cur.Y, pts[0].X, pts[0].Y);
                DrawPolylineDevice(dc, pts, closed: false);
            }
            var endLp = dc.DpToLp(pts[^1].X, pts[^1].Y);
            dc.S.CurX = endLp.X; dc.S.CurY = endLp.Y;
        }
        return true;
    }
}
