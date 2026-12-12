using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GdiGradientFill
{
    public static bool Call(uint hdc, uint pVertex, uint nVertex, uint pMesh, uint nMesh, uint ulMode)
    {
        var dc = GetDc(hdc);
        if (dc == null || pVertex == 0 || pMesh == 0) return false;
        if (ulMode is 0 or 1) // GRADIENT_FILL_RECT_H or GRADIENT_FILL_RECT_V
        {
            for (uint i = 0; i < nMesh; i++)
            {
                uint u = M.Read32(pMesh + i * 8), l = M.Read32(pMesh + i * 8 + 4);
                if (u >= nVertex || l >= nVertex) continue;
                uint v0 = pVertex + u * 16, v1 = pVertex + l * 16;
                var p0 = dc.LpToDp((int)M.Read32(v0), (int)M.Read32(v0 + 4));
                var p1 = dc.LpToDp((int)M.Read32(v1), (int)M.Read32(v1 + 4));
                int x0 = Math.Min(p0.X, p1.X), x1 = Math.Max(p0.X, p1.X);
                int y0 = Math.Min(p0.Y, p1.Y), y1 = Math.Max(p0.Y, p1.Y);
                int r0 = M.Read16(v0 + 8) >> 8, g0 = M.Read16(v0 + 10) >> 8, b0 = M.Read16(v0 + 12) >> 8;
                int r1 = M.Read16(v1 + 8) >> 8, g1 = M.Read16(v1 + 10) >> 8, b1 = M.Read16(v1 + 12) >> 8;
                int span = ulMode == 0 ? Math.Max(1, x1 - x0) : Math.Max(1, y1 - y0);
                for (int y = y0; y < y1; y++)
                    for (int x = x0; x < x1; x++)
                    {
                        if (!IsPointVisible(dc, x, y)) continue;
                        int t = ulMode == 0 ? x - x0 : y - y0;
                        uint r = (uint)(r0 + (r1 - r0) * t / span);
                        uint g = (uint)(g0 + (g1 - g0) * t / span);
                        uint b = (uint)(b0 + (b1 - b0) * t / span);
                        dc.Surface.SetPixelBgra(x, y, 0xFF000000u | (r << 16) | (g << 8) | b);
                    }
            }
            return true;
        }
        return true;
    }
}
