using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class PlgBlt
{
    public static bool Call(uint hdcDest, uint lpPoint, uint hdcSrc, int xSrc, int ySrc, int width, int height,
                            uint hbmMask, int xMask, int yMask)
    {
        var dst = GetDc(hdcDest);
        var src = GetDc(hdcSrc);
        if (dst == null || src == null || lpPoint == 0 || width <= 0 || height <= 0) return false;
        var p0 = dst.LpToDp(ReadPoint(lpPoint).X, ReadPoint(lpPoint).Y);
        var p1 = dst.LpToDp(ReadPoint(lpPoint + 8).X, ReadPoint(lpPoint + 8).Y);
        var p2 = dst.LpToDp(ReadPoint(lpPoint + 16).X, ReadPoint(lpPoint + 16).Y);
        int ux = p1.X - p0.X, uy = p1.Y - p0.Y;
        int vx = p2.X - p0.X, vy = p2.Y - p0.Y;
        int minX = Math.Min(Math.Min(p0.X, p1.X), Math.Min(p2.X, p1.X + vx));
        int maxX = Math.Max(Math.Max(p0.X, p1.X), Math.Max(p2.X, p1.X + vx));
        int minY = Math.Min(Math.Min(p0.Y, p1.Y), Math.Min(p2.Y, p1.Y + vy));
        int maxY = Math.Max(Math.Max(p0.Y, p1.Y), Math.Max(p2.Y, p1.Y + vy));
        double det = (double)ux * vy - (double)uy * vx;
        if (Math.Abs(det) < 1e-6) return true;
        for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                if (!IsPointVisible(dst, x, y)) continue;
                double dx = x - p0.X, dy = y - p0.Y;
                double u = (dx * vy - dy * vx) / det;
                double v = (ux * dy - uy * dx) / det;
                if (u < 0 || u >= 1 || v < 0 || v >= 1) continue;
                int sx = xSrc + (int)(u * width), sy = ySrc + (int)(v * height);
                dst.Surface.SetPixelBgra(x, y, src.Surface.GetPixelBgra(sx, sy));
            }
        return true;
    }
}
