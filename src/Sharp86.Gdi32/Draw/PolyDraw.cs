using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class PolyDraw
{
    public static bool Call(uint hdc, uint pPts, uint pTypes, int cpt)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || pTypes == 0 || cpt <= 0) return false;
        var subStart = dc.LpToDp(dc.S.CurX, dc.S.CurY);
        for (int i = 0; i < cpt; i++)
        {
            var lp = ReadPoint(pPts + (uint)i * 8);
            var dp = dc.LpToDp(lp.X, lp.Y);
            byte t = M.Read8(pTypes + (uint)i);
            byte baseT = (byte)(t & ~PT_CLOSEFIGURE);
            if (dc.PathOpen)
            {
                dc.PathPoints.Add(new PathPoint { X = dp.X, Y = dp.Y, Type = t });
            }
            else if (baseT == PT_MOVETO)
            {
                subStart = dp;
            }
            else if (baseT == PT_LINETO)
            {
                var cur = dc.LpToDp(dc.S.CurX, dc.S.CurY);
                DrawLineDevice(dc, cur.X, cur.Y, dp.X, dp.Y);
                if ((t & PT_CLOSEFIGURE) != 0) DrawLineDevice(dc, dp.X, dp.Y, subStart.X, subStart.Y);
            }
            else if (baseT == PT_BEZIERTO && i + 2 < cpt)
            {
                var cur = dc.LpToDp(dc.S.CurX, dc.S.CurY);
                var lp2 = ReadPoint(pPts + (uint)(i + 1) * 8);
                var lp3 = ReadPoint(pPts + (uint)(i + 2) * 8);
                var flat = new List<GdiPoint> { cur };
                FlattenBezier(cur, dp, dc.LpToDp(lp2.X, lp2.Y), dc.LpToDp(lp3.X, lp3.Y), flat);
                DrawPolylineDevice(dc, flat.ToArray(), closed: false);
                lp = lp3;
                dp = flat[^1];
                byte tEnd = M.Read8(pTypes + (uint)(i + 2));
                if ((tEnd & PT_CLOSEFIGURE) != 0) DrawLineDevice(dc, dp.X, dp.Y, subStart.X, subStart.Y);
                i += 2;
            }
            dc.S.CurX = lp.X; dc.S.CurY = lp.Y;
        }
        return true;
    }
}
