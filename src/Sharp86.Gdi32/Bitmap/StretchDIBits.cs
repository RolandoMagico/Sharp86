using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class StretchDIBits
{
    public static int Call(uint hdc, int xDest, int yDest, int destWidth, int destHeight,
                           int xSrc, int ySrc, int srcWidth, int srcHeight,
                           uint pBits, uint pbmi, uint usage, uint rop)
    {
        var dc = GetDc(hdc);
        if (dc == null) return 0;
        var pixels = DecodeDibBits(dc, pbmi, pBits, out var info);
        if (pixels == null) return 0;
        var tmpBmp = new GdiBitmap { Width = info.Width, Height = info.Height, BitsPerPixel = 32, Pixels = pixels };
        var tmpDc = new GdiDc { IsMemory = true };
        State.InitDcDefaults(tmpDc, tmpBmp);
        var p0 = dc.LpToDp(xDest, yDest);
        var p1 = dc.LpToDp(xDest + destWidth, yDest + destHeight);
        StretchBlitRect(dc, p0.X, p0.Y, p1.X - p0.X, p1.Y - p0.Y, tmpDc, xSrc, ySrc, srcWidth, srcHeight, rop);
        return Math.Abs(srcHeight);
    }
}
