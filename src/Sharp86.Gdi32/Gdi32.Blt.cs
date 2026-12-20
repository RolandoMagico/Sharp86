using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>gdi32.dll: block transfers and raster operations.</content>
public static partial class Gdi32
{
    [Export]
    public static bool BitBlt(uint hdcDst, int x, int y, int cx, int cy, uint hdcSrc, int x1, int y1, uint rop)
    {
        var dst = GetDc(hdcDst);
        if (dst == null)
        {
            return false;
        }

        var src = hdcSrc != 0 ? GetDc(hdcSrc) : null;
        var d0 = dst.LpToDp(x, y);
        var d1 = dst.LpToDp(x + cx, y + cy);
        var s0 = src != null ? src.LpToDp(x1, y1) : new GdiPoint(x1, y1);
        StretchBlitRect(dst, d0.X, d0.Y, d1.X - d0.X, d1.Y - d0.Y, src, s0.X, s0.Y, d1.X - d0.X, d1.Y - d0.Y, rop);
        return true;
    }

    [Export]
    public static bool GdiAlphaBlend(
        uint hdcDst,
        int xDest,
        int yDest,
        int wDest,
        int hDest,
        uint hdcSrc,
        int xSrc,
        int ySrc,
        int wSrc,
        int hSrc,
        uint blendFunction)
    {
        var dst = GetDc(hdcDst);
        var src = GetDc(hdcSrc);
        if (dst == null || src == null || wDest <= 0 || hDest <= 0 || wSrc <= 0 || hSrc <= 0)
        {
            return false;
        }

        byte sca = (byte)((blendFunction >> 16) & 0xFF);
        bool perPixel = ((blendFunction >> 24) & 1) != 0; // AC_SRC_ALPHA
        var d0 = dst.LpToDp(xDest, yDest);
        var s0 = src.LpToDp(xSrc, ySrc);

        for (int py = 0; py < hDest; py++)
        {
            int sy = s0.Y + (py * hSrc / hDest);
            int dy = d0.Y + py;
            for (int px = 0; px < wDest; px++)
            {
                int dx = d0.X + px;
                if (!IsPointVisible(dst, dx, dy))
                {
                    continue;
                }

                int sx = s0.X + (px * wSrc / wDest);
                uint sp = src.Surface.GetPixelBgra(sx, sy);
                uint dp = dst.Surface.GetPixelBgra(dx, dy);
                uint sa = perPixel ? ((sp >> 24) & 0xFF) * sca / 255u : sca;
                uint inv = 255u - sa;
                uint sr = (sp >> 16) & 0xFF, sg = (sp >> 8) & 0xFF, sb = sp & 0xFF;
                uint dr = (dp >> 16) & 0xFF, dg = (dp >> 8) & 0xFF, db = dp & 0xFF;
                uint r = perPixel ? Math.Min(255u, (sr * sca / 255u) + (dr * inv / 255u)) : ((sr * sa) + (dr * inv)) / 255u;
                uint g = perPixel ? Math.Min(255u, (sg * sca / 255u) + (dg * inv / 255u)) : ((sg * sa) + (dg * inv)) / 255u;
                uint b = perPixel ? Math.Min(255u, (sb * sca / 255u) + (db * inv / 255u)) : ((sb * sa) + (db * inv)) / 255u;
                dst.Surface.SetPixelBgra(dx, dy, 0xFF000000u | (r << 16) | (g << 8) | b);
            }
        }

        return true;
    }

    [Export]
    public static bool GdiGradientFill(uint hdc, uint pVertex, uint nVertex, uint pMesh, uint nMesh, uint ulMode)
    {
        var dc = GetDc(hdc);
        if (dc == null || pVertex == 0 || pMesh == 0)
        {
            return false;
        }

        if (ulMode is 0 or 1)
        {
            // GRADIENT_FILL_RECT_H or GRADIENT_FILL_RECT_V
            for (uint i = 0; i < nMesh; i++)
            {
                uint u = M.Read32(pMesh + (i * 8)), l = M.Read32(pMesh + (i * 8) + 4);
                if (u >= nVertex || l >= nVertex)
                {
                    continue;
                }

                uint v0 = pVertex + (u * 16), v1 = pVertex + (l * 16);
                var p0 = dc.LpToDp((int)M.Read32(v0), (int)M.Read32(v0 + 4));
                var p1 = dc.LpToDp((int)M.Read32(v1), (int)M.Read32(v1 + 4));
                int x0 = Math.Min(p0.X, p1.X), x1 = Math.Max(p0.X, p1.X);
                int y0 = Math.Min(p0.Y, p1.Y), y1 = Math.Max(p0.Y, p1.Y);
                int r0 = M.Read16(v0 + 8) >> 8, g0 = M.Read16(v0 + 10) >> 8, b0 = M.Read16(v0 + 12) >> 8;
                int r1 = M.Read16(v1 + 8) >> 8, g1 = M.Read16(v1 + 10) >> 8, b1 = M.Read16(v1 + 12) >> 8;
                int span = ulMode == 0 ? Math.Max(1, x1 - x0) : Math.Max(1, y1 - y0);
                for (int y = y0; y < y1; y++)
                {
                    for (int x = x0; x < x1; x++)
                    {
                        if (!IsPointVisible(dc, x, y))
                        {
                            continue;
                        }

                        int t = ulMode == 0 ? x - x0 : y - y0;
                        uint r = (uint)(r0 + ((r1 - r0) * t / span));
                        uint g = (uint)(g0 + ((g1 - g0) * t / span));
                        uint b = (uint)(b0 + ((b1 - b0) * t / span));
                        dc.Surface.SetPixelBgra(x, y, 0xFF000000u | (r << 16) | (g << 8) | b);
                    }
                }
            }

            return true;
        }

        return true;
    }

    [Export]
    public static bool GdiTransparentBlt(
        uint hdcDst,
        int xDest,
        int yDest,
        int wDest,
        int hDest,
        uint hdcSrc,
        int xSrc,
        int ySrc,
        int wSrc,
        int hSrc,
        uint crTransparent)
    {
        var dst = GetDc(hdcDst);
        var src = GetDc(hdcSrc);
        if (dst == null || src == null || wDest <= 0 || hDest <= 0 || wSrc <= 0 || hSrc <= 0)
        {
            return false;
        }

        uint transBgra = ColorRefToBgra(crTransparent) & 0x00FFFFFFu;
        var d0 = dst.LpToDp(xDest, yDest);
        var s0 = src.LpToDp(xSrc, ySrc);
        for (int py = 0; py < hDest; py++)
        {
            int sy = s0.Y + (py * hSrc / hDest);
            int dy = d0.Y + py;
            for (int px = 0; px < wDest; px++)
            {
                int dx = d0.X + px;
                if (!IsPointVisible(dst, dx, dy))
                {
                    continue;
                }

                int sx = s0.X + (px * wSrc / wDest);
                uint sp = src.Surface.GetPixelBgra(sx, sy);
                if ((sp & 0x00FFFFFFu) == transBgra)
                {
                    continue;
                }

                dst.Surface.SetPixelBgra(dx, dy, sp | 0xFF000000u);
            }
        }

        return true;
    }

    [Export]
    public static bool MaskBlt(
        uint hdcDst,
        int xDest,
        int yDest,
        int width,
        int height,
        uint hdcSrc,
        int xSrc,
        int ySrc,
        uint hbmMask,
        int xMask,
        int yMask,
        uint rop)
    {
        var dst = GetDc(hdcDst);
        if (dst == null)
        {
            return false;
        }

        var mask = hbmMask != 0 ? E.Handles.Get<GdiBitmap>(hbmMask) : null;
        if (mask == null)
        {
            return BitBlt(hdcDst, xDest, yDest, width, height, hdcSrc, xSrc, ySrc, rop);
        }

        var src = hdcSrc != 0 ? GetDc(hdcSrc) : null;
        uint fgRop = rop & 0x00FF0000u;
        uint bgRop = (rop >> 8) & 0x00FF0000u;
        var d0 = dst.LpToDp(xDest, yDest);
        var s0 = src != null ? src.LpToDp(xSrc, ySrc) : new GdiPoint(xSrc, ySrc);
        for (int py = 0; py < height; py++)
        {
            for (int px = 0; px < width; px++)
            {
                int dx = d0.X + px, dy = d0.Y + py;
                if (!IsPointVisible(dst, dx, dy))
                {
                    continue;
                }

                bool m = (mask.GetPixelBgra(xMask + px, yMask + py) & 0xFFFFFF) != 0;
                uint s = src != null ? src.Surface.GetPixelBgra(s0.X + px, s0.Y + py) : 0;
                uint p = SampleBrush(dst, dx, dy, out uint pb) ? pb : 0xFFFFFFFFu;
                uint d = dst.Surface.GetPixelBgra(dx, dy);
                dst.Surface.SetPixelBgra(dx, dy, ApplyRop3(m ? fgRop : bgRop, p, s, d));
            }
        }

        return true;
    }

    [Export]
    public static bool PatBlt(uint hdc, int x, int y, int w, int h, uint rop)
    {
        var dst = GetDc(hdc);
        if (dst == null)
        {
            return false;
        }

        var d0 = dst.LpToDp(x, y);
        var d1 = dst.LpToDp(x + w, y + h);
        StretchBlitRect(dst, d0.X, d0.Y, d1.X - d0.X, d1.Y - d0.Y, null, 0, 0, 0, 0, rop);
        return true;
    }

    [Export]
    public static bool PlgBlt(
        uint hdcDest,
        uint lpPoint,
        uint hdcSrc,
        int xSrc,
        int ySrc,
        int width,
        int height,
        uint hbmMask,
        int xMask,
        int yMask)
    {
        var dst = GetDc(hdcDest);
        var src = GetDc(hdcSrc);
        if (dst == null || src == null || lpPoint == 0 || width <= 0 || height <= 0)
        {
            return false;
        }

        var p0 = dst.LpToDp(ReadPoint(lpPoint).X, ReadPoint(lpPoint).Y);
        var p1 = dst.LpToDp(ReadPoint(lpPoint + 8).X, ReadPoint(lpPoint + 8).Y);
        var p2 = dst.LpToDp(ReadPoint(lpPoint + 16).X, ReadPoint(lpPoint + 16).Y);
        int ux = p1.X - p0.X, uy = p1.Y - p0.Y;
        int vx = p2.X - p0.X, vy = p2.Y - p0.Y;
        int minX = Math.Min(Math.Min(p0.X, p1.X), Math.Min(p2.X, p1.X + vx));
        int maxX = Math.Max(Math.Max(p0.X, p1.X), Math.Max(p2.X, p1.X + vx));
        int minY = Math.Min(Math.Min(p0.Y, p1.Y), Math.Min(p2.Y, p1.Y + vy));
        int maxY = Math.Max(Math.Max(p0.Y, p1.Y), Math.Max(p2.Y, p1.Y + vy));
        double det = ((double)ux * vy) - ((double)uy * vx);
        if (Math.Abs(det) < 1e-6)
        {
            return true;
        }

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                if (!IsPointVisible(dst, x, y))
                {
                    continue;
                }

                double dx = x - p0.X, dy = y - p0.Y;
                double u = ((dx * vy) - (dy * vx)) / det;
                double v = ((ux * dy) - (uy * dx)) / det;
                if (u < 0 || u >= 1 || v < 0 || v >= 1)
                {
                    continue;
                }

                int sx = xSrc + (int)(u * width), sy = ySrc + (int)(v * height);
                dst.Surface.SetPixelBgra(x, y, src.Surface.GetPixelBgra(sx, sy));
            }
        }

        return true;
    }

    [Export]
    public static bool StretchBlt(
        uint hdcDst,
        int xDest,
        int yDest,
        int wDest,
        int hDest,
        uint hdcSrc,
        int xSrc,
        int ySrc,
        int wSrc,
        int hSrc,
        uint rop)
    {
        var dst = GetDc(hdcDst);
        if (dst == null)
        {
            return false;
        }

        var src = hdcSrc != 0 ? GetDc(hdcSrc) : null;
        var d0 = dst.LpToDp(xDest, yDest);
        var d1 = dst.LpToDp(xDest + wDest, yDest + hDest);
        var s0 = src != null ? src.LpToDp(xSrc, ySrc) : new GdiPoint(xSrc, ySrc);
        var s1 = src != null ? src.LpToDp(xSrc + wSrc, ySrc + hSrc) : new GdiPoint(xSrc + wSrc, ySrc + hSrc);
        StretchBlitRect(dst, d0.X, d0.Y, d1.X - d0.X, d1.Y - d0.Y, src, s0.X, s0.Y, s1.X - s0.X, s1.Y - s0.Y, rop);
        return true;
    }
}
