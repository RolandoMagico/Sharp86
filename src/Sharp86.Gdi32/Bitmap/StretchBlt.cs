using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class StretchBlt
{
    public static bool Call(uint hdcDst, int xDest, int yDest, int wDest, int hDest,
                            uint hdcSrc, int xSrc, int ySrc, int wSrc, int hSrc, uint rop)
    {
        var dst = GetDc(hdcDst);
        if (dst == null) return false;
        var src = hdcSrc != 0 ? GetDc(hdcSrc) : null;
        var d0 = dst.LpToDp(xDest, yDest);
        var d1 = dst.LpToDp(xDest + wDest, yDest + hDest);
        var s0 = src != null ? src.LpToDp(xSrc, ySrc) : new GdiPoint(xSrc, ySrc);
        var s1 = src != null ? src.LpToDp(xSrc + wSrc, ySrc + hSrc) : new GdiPoint(xSrc + wSrc, ySrc + hSrc);
        StretchBlitRect(dst, d0.X, d0.Y, d1.X - d0.X, d1.Y - d0.Y, src, s0.X, s0.Y, s1.X - s0.X, s1.Y - s0.Y, rop);
        return true;
    }
}
