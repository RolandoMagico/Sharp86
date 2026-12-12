using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GdiTransparentBlt
{
    public static bool Call(uint hdcDst, int xDest, int yDest, int wDest, int hDest,
                            uint hdcSrc, int xSrc, int ySrc, int wSrc, int hSrc, uint crTransparent)
    {
        var dst = GetDc(hdcDst);
        var src = GetDc(hdcSrc);
        if (dst == null || src == null || wDest <= 0 || hDest <= 0 || wSrc <= 0 || hSrc <= 0) return false;
        uint transBgra = ColorRefToBgra(crTransparent) & 0x00FFFFFFu;
        var d0 = dst.LpToDp(xDest, yDest);
        var s0 = src.LpToDp(xSrc, ySrc);
        for (int py = 0; py < hDest; py++)
        {
            int sy = s0.Y + py * hSrc / hDest;
            int dy = d0.Y + py;
            for (int px = 0; px < wDest; px++)
            {
                int dx = d0.X + px;
                if (!IsPointVisible(dst, dx, dy)) continue;
                int sx = s0.X + px * wSrc / wDest;
                uint sp = src.Surface.GetPixelBgra(sx, sy);
                if ((sp & 0x00FFFFFFu) == transBgra) continue;
                dst.Surface.SetPixelBgra(dx, dy, sp | 0xFF000000u);
            }
        }
        return true;
    }
}
