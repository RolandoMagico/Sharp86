using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetDIBitsToDevice
{
    public static int Call(uint hdc, int xDest, int yDest, uint w, uint h, int xSrc, int ySrc,
                           uint startScan, uint cLines, uint pBits, uint pbmi, uint colorUse)
    {
        var dc = GetDc(hdc);
        if (dc == null) return 0;
        var pixels = DecodeDibBits(dc, pbmi, pBits, out var info);
        if (pixels == null) return 0;
        var dp = dc.LpToDp(xDest, yDest);
        int cw = (int)Math.Min(w, (uint)Math.Max(0, info.Width - xSrc));
        int ch = (int)Math.Min(h, (uint)Math.Max(0, info.Height - ySrc));
        for (int py = 0; py < ch; py++)
            for (int px = 0; px < cw; px++)
            {
                int dx = dp.X + px, dy = dp.Y + py;
                if (IsPointVisible(dc, dx, dy))
                    dc.Surface.SetPixelBgra(dx, dy, pixels[(ySrc + py) * info.Width + (xSrc + px)]);
            }
        return ch;
    }
}
