using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreatePolyPolygonRgn
{
    public static uint Call(uint pPts, uint pCounts, int cPolys, int fillMode)
    {
        if (pPts == 0 || pCounts == 0 || cPolys <= 0) return 0;
        var contours = new GdiPoint[cPolys][];
        uint off = 0;
        for (int p = 0; p < cPolys; p++)
        {
            int n = Math.Max(0, (int)M.Read32(pCounts + (uint)p * 4));
            contours[p] = new GdiPoint[n];
            for (int i = 0; i < n; i++) contours[p][i] = ReadPoint(pPts + (off + (uint)i) * 8);
            off += (uint)n;
        }
        return CreatePolygonRgn.RasterizeContours(contours, fillMode);
    }
}
