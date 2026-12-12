using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetBitmapBits
{
    public static int Call(uint hbm, int cb, uint pBits)
    {
        var bmp = E.Handles.Get<GdiBitmap>(hbm);
        if (bmp == null || pBits == 0 || cb <= 0) return 0;
        return WriteBitsToBitmap(bmp, pBits, cb);
    }

    public static int WriteBitsToBitmap(GdiBitmap bmp, uint pBits, int cb)
    {
        int stride = bmp.WidthBytes;
        int total = Math.Min(cb, stride * bmp.Height);
        for (int y = 0; y < bmp.Height; y++)
        {
            int rowOff = y * stride;
            if (rowOff >= total) break;
            for (int x = 0; x < bmp.Width; x++)
            {
                if (bmp.BitsPerPixel == 32 && rowOff + x * 4 + 3 < total)
                    bmp.SetPixelBgra(x, y, M.Read32(pBits + (uint)(rowOff + x * 4)) | 0xFF000000u);
                else if (bmp.BitsPerPixel == 24 && rowOff + x * 3 + 2 < total)
                {
                    uint p = pBits + (uint)(rowOff + x * 3);
                    bmp.SetPixelBgra(x, y, 0xFF000000u | ((uint)M.Read8(p + 2) << 16) | ((uint)M.Read8(p + 1) << 8) | M.Read8(p));
                }
                else if (bmp.BitsPerPixel == 16 && rowOff + x * 2 + 1 < total)
                    bmp.SetPixelBgra(x, y, UnpackBitfields(M.Read16(pBits + (uint)(rowOff + x * 2)), 0x7C00, 0x03E0, 0x001F));
                else if (bmp.BitsPerPixel == 1 && rowOff + (x >> 3) < total)
                {
                    byte b = M.Read8(pBits + (uint)(rowOff + (x >> 3)));
                    bool on = (b & (0x80 >> (x & 7))) != 0;
                    bmp.SetPixelBgra(x, y, on ? 0xFFFFFFFFu : 0xFF000000u);
                }
            }
        }
        return total;
    }
}
