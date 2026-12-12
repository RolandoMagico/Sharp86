using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class PolyPolyline
{
    public static bool Call(uint hdc, uint pPts, uint pCounts, uint cPolys)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || pCounts == 0) return false;
        uint off = 0;
        for (uint p = 0; p < cPolys; p++)
        {
            int n = (int)M.Read32(pCounts + p * 4);
            if (n >= 2) Polyline.Call(hdc, pPts + off * 8, n);
            off += (uint)Math.Max(0, n);
        }
        return true;
    }
}
