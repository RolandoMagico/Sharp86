using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetDIBits
{
    public static int Call(uint hdc, uint hbm, uint start, uint cLines, uint pBits, uint pbmi, uint usage)
    {
        var bmp = E.Handles.Get<GdiBitmap>(hbm);
        if (bmp == null) return 0;
        var pixels = DecodeDibBits(GetDc(hdc), pbmi, pBits, out var info);
        if (pixels == null) return 0;
        int w = Math.Min(bmp.Width, info.Width);
        int end = (int)Math.Min((uint)Math.Min(bmp.Height, info.Height), start + cLines);
        int copied = 0;
        for (int line = (int)start; line < end; line++)
        {
            int y = info.TopDown ? line : (info.Height - 1 - line);
            if ((uint)y < (uint)bmp.Height && (uint)y < (uint)info.Height)
            {
                for (int x = 0; x < w; x++)
                    bmp.SetPixelBgra(x, y, pixels[y * info.Width + x]);
                copied++;
            }
        }
        return copied;
    }
}
