using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class BitBlt
{
    public static bool Call(uint hdcDst, int x, int y, int cx, int cy, uint hdcSrc, int x1, int y1, uint rop)
    {
        var dst = GetDc(hdcDst);
        if (dst == null) return false;
        var src = hdcSrc != 0 ? GetDc(hdcSrc) : null;
        var d0 = dst.LpToDp(x, y);
        var d1 = dst.LpToDp(x + cx, y + cy);
        var s0 = src != null ? src.LpToDp(x1, y1) : new GdiPoint(x1, y1);
        StretchBlitRect(dst, d0.X, d0.Y, d1.X - d0.X, d1.Y - d0.Y, src, s0.X, s0.Y, d1.X - d0.X, d1.Y - d0.Y, rop);
        return true;
    }
}
