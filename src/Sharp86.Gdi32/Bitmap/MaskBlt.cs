using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class MaskBlt
{
    public static bool Call(uint hdcDst, int xDest, int yDest, int width, int height,
                            uint hdcSrc, int xSrc, int ySrc, uint hbmMask, int xMask, int yMask, uint rop)
    {
        var dst = GetDc(hdcDst);
        if (dst == null) return false;
        var mask = hbmMask != 0 ? E.Handles.Get<GdiBitmap>(hbmMask) : null;
        if (mask == null) return BitBlt.Call(hdcDst, xDest, yDest, width, height, hdcSrc, xSrc, ySrc, rop);
        var src = hdcSrc != 0 ? GetDc(hdcSrc) : null;
        uint fgRop = rop & 0x00FF0000u;
        uint bgRop = (rop >> 8) & 0x00FF0000u;
        var d0 = dst.LpToDp(xDest, yDest);
        var s0 = src != null ? src.LpToDp(xSrc, ySrc) : new GdiPoint(xSrc, ySrc);
        for (int py = 0; py < height; py++)
            for (int px = 0; px < width; px++)
            {
                int dx = d0.X + px, dy = d0.Y + py;
                if (!IsPointVisible(dst, dx, dy)) continue;
                bool m = (mask.GetPixelBgra(xMask + px, yMask + py) & 0xFFFFFF) != 0;
                uint s = src != null ? src.Surface.GetPixelBgra(s0.X + px, s0.Y + py) : 0;
                uint p = SampleBrush(dst, dx, dy, out uint pb) ? pb : 0xFFFFFFFFu;
                uint d = dst.Surface.GetPixelBgra(dx, dy);
                dst.Surface.SetPixelBgra(dx, dy, ApplyRop3(m ? fgRop : bgRop, p, s, d));
            }
        return true;
    }
}
