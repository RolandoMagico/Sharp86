using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GdiAlphaBlend
{
    public static bool Call(uint hdcDst, int xDest, int yDest, int wDest, int hDest,
                            uint hdcSrc, int xSrc, int ySrc, int wSrc, int hSrc, uint blendFunction)
    {
        var dst = GetDc(hdcDst);
        var src = GetDc(hdcSrc);
        if (dst == null || src == null || wDest <= 0 || hDest <= 0 || wSrc <= 0 || hSrc <= 0) return false;
        byte sca = (byte)((blendFunction >> 16) & 0xFF);
        bool perPixel = ((blendFunction >> 24) & 1) != 0; // AC_SRC_ALPHA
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
                uint dp = dst.Surface.GetPixelBgra(dx, dy);
                uint sa = perPixel ? ((sp >> 24) & 0xFF) * sca / 255u : sca;
                uint inv = 255u - sa;
                uint sr = (sp >> 16) & 0xFF, sg = (sp >> 8) & 0xFF, sb = sp & 0xFF;
                uint dr = (dp >> 16) & 0xFF, dg = (dp >> 8) & 0xFF, db = dp & 0xFF;
                uint r = perPixel ? Math.Min(255u, sr * sca / 255u + dr * inv / 255u) : (sr * sa + dr * inv) / 255u;
                uint g = perPixel ? Math.Min(255u, sg * sca / 255u + dg * inv / 255u) : (sg * sa + dg * inv) / 255u;
                uint b = perPixel ? Math.Min(255u, sb * sca / 255u + db * inv / 255u) : (sb * sa + db * inv) / 255u;
                dst.Surface.SetPixelBgra(dx, dy, 0xFF000000u | (r << 16) | (g << 8) | b);
            }
        }
        return true;
    }
}
