using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetBitmapBits
{
    public static int Call(uint hbm, int cb, uint pBits)
    {
        var bmp = E.Handles.Get<GdiBitmap>(hbm);
        if (bmp == null) return 0;
        int stride = bmp.WidthBytes;
        int total = stride * bmp.Height;
        if (pBits == 0) return total;
        int written = 0;
        for (int y = 0; y < bmp.Height && written < cb; y++)
        {
            for (int byteIdx = 0; byteIdx < stride && written < cb; byteIdx++)
            {
                byte val = 0;
                if (bmp.BitsPerPixel == 32)
                {
                    int x = byteIdx >> 2;
                    uint c = x < bmp.Width ? bmp.GetPixelBgra(x, y) : 0;
                    val = (byte)((c >> ((byteIdx & 3) * 8)) & 0xFF);
                }
                else if (bmp.BitsPerPixel == 24)
                {
                    int x = byteIdx / 3;
                    if (x < bmp.Width)
                    {
                        uint c = bmp.GetPixelBgra(x, y);
                        val = (byte)((c >> ((byteIdx % 3) * 8)) & 0xFF);
                    }
                }
                else if (bmp.BitsPerPixel == 1)
                {
                    for (int bit = 0; bit < 8; bit++)
                    {
                        int x = byteIdx * 8 + bit;
                        if (x < bmp.Width && (bmp.GetPixelBgra(x, y) & 0xFFFFFF) != 0)
                            val |= (byte)(0x80 >> bit);
                    }
                }
                M.Write8(pBits + (uint)written, val);
                written++;
            }
        }
        return written;
    }
}
