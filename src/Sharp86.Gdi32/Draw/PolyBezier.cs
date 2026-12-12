using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class PolyBezier
{
    public static bool Call(uint hdc, uint pPts, uint cpt)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || cpt < 4 || (cpt - 1) % 3 != 0) return false;
        var p0 = ReadPoint(pPts);
        var d0 = dc.LpToDp(p0.X, p0.Y);
        if (dc.PathOpen)
        {
            dc.PathPoints.Add(new PathPoint { X = d0.X, Y = d0.Y, Type = PT_MOVETO });
            for (uint i = 1; i < cpt; i++)
            {
                var lp = ReadPoint(pPts + i * 8);
                var dp = dc.LpToDp(lp.X, lp.Y);
                dc.PathPoints.Add(new PathPoint { X = dp.X, Y = dp.Y, Type = PT_BEZIERTO });
            }
            return true;
        }
        var flat = new List<GdiPoint> { d0 };
        for (uint i = 1; i + 2 < cpt; i += 3)
        {
            var lp1 = ReadPoint(pPts + i * 8);
            var lp2 = ReadPoint(pPts + (i + 1) * 8);
            var lp3 = ReadPoint(pPts + (i + 2) * 8);
            FlattenBezier(flat[^1], dc.LpToDp(lp1.X, lp1.Y), dc.LpToDp(lp2.X, lp2.Y), dc.LpToDp(lp3.X, lp3.Y), flat);
        }
        DrawPolylineDevice(dc, flat.ToArray(), closed: false);
        return true;
    }
}
