using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class PolyPolygon
{
    public static bool Call(uint hdc, uint pPts, uint pCounts, int cPolys)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || pCounts == 0 || cPolys <= 0) return false;
        var contours = new GdiPoint[cPolys][];
        uint off = 0;
        for (int p = 0; p < cPolys; p++)
        {
            int n = Math.Max(0, (int)M.Read32(pCounts + (uint)p * 4));
            var arr = new GdiPoint[n];
            for (int i = 0; i < n; i++)
            {
                var lp = ReadPoint(pPts + (off + (uint)i) * 8);
                arr[i] = dc.LpToDp(lp.X, lp.Y);
            }
            contours[p] = arr;
            off += (uint)n;
        }
        if (dc.PathOpen)
        {
            foreach (var c in contours) RecordPathPolyline(dc, c, closed: true, moveFirst: true);
            return true;
        }
        FillPolygonDevice(dc, contours, dc.S.PolyFillMode);
        foreach (var c in contours) DrawPolygonOutlineDevice(dc, c);
        return true;
    }
}
