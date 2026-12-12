using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class PolyBezierTo
{
    public static bool Call(uint hdc, uint pPts, uint cpt)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || cpt < 3 || cpt % 3 != 0) return false;
        var d0 = dc.LpToDp(dc.S.CurX, dc.S.CurY);
        GdiPoint lastLp = new(dc.S.CurX, dc.S.CurY);
        if (dc.PathOpen)
        {
            if (dc.PathPoints.Count == 0)
                dc.PathPoints.Add(new PathPoint { X = d0.X, Y = d0.Y, Type = PT_MOVETO });
            for (uint i = 0; i < cpt; i++)
            {
                lastLp = ReadPoint(pPts + i * 8);
                var dp = dc.LpToDp(lastLp.X, lastLp.Y);
                dc.PathPoints.Add(new PathPoint { X = dp.X, Y = dp.Y, Type = PT_BEZIERTO });
            }
            dc.S.CurX = lastLp.X; dc.S.CurY = lastLp.Y;
            return true;
        }
        var flat = new List<GdiPoint> { d0 };
        for (uint i = 0; i + 2 < cpt; i += 3)
        {
            var lp1 = ReadPoint(pPts + i * 8);
            var lp2 = ReadPoint(pPts + (i + 1) * 8);
            lastLp = ReadPoint(pPts + (i + 2) * 8);
            FlattenBezier(flat[^1], dc.LpToDp(lp1.X, lp1.Y), dc.LpToDp(lp2.X, lp2.Y), dc.LpToDp(lastLp.X, lastLp.Y), flat);
        }
        DrawPolylineDevice(dc, flat.ToArray(), closed: false);
        dc.S.CurX = lastLp.X; dc.S.CurY = lastLp.Y;
        return true;
    }
}
