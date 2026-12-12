using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class PolylineTo
{
    public static bool Call(uint hdc, uint pPts, uint cpt)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || cpt == 0) return false;
        var start = dc.LpToDp(dc.S.CurX, dc.S.CurY);
        var pts = new GdiPoint[cpt + 1];
        pts[0] = start;
        GdiPoint lastLp = new(dc.S.CurX, dc.S.CurY);
        for (int i = 0; i < (int)cpt; i++)
        {
            lastLp = ReadPoint(pPts + (uint)i * 8);
            pts[i + 1] = dc.LpToDp(lastLp.X, lastLp.Y);
        }
        if (dc.PathOpen) RecordPathPolyline(dc, pts.AsSpan(1), closed: false, moveFirst: dc.PathPoints.Count == 0);
        else DrawPolylineDevice(dc, pts, closed: false);
        dc.S.CurX = lastLp.X; dc.S.CurY = lastLp.Y;
        return true;
    }
}
