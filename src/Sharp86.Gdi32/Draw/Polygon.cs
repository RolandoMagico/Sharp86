using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class Polygon
{
    public static bool Call(uint hdc, uint pPts, int cpt)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || cpt < 2) return false;
        var pts = new GdiPoint[cpt];
        for (int i = 0; i < cpt; i++)
        {
            var lp = ReadPoint(pPts + (uint)i * 8);
            pts[i] = dc.LpToDp(lp.X, lp.Y);
        }
        if (dc.PathOpen) { RecordPathPolyline(dc, pts, closed: true, moveFirst: true); return true; }
        FillPolygonDevice(dc, [pts], dc.S.PolyFillMode);
        DrawPolygonOutlineDevice(dc, pts);
        return true;
    }
}
