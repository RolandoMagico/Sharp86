using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateBitmap
{
    public static uint Call(int width, int height, uint planes, uint bitCount, uint pBits)
    {
        if (width < 0 || height < 0) return 0;
        int w = Math.Max(1, width), h = Math.Max(1, height);
        ushort bpp = (ushort)(bitCount == 0 ? 1 : bitCount);
        var bmp = new GdiBitmap { Width = w, Height = h, Planes = (ushort)Math.Max(1u, planes), BitsPerPixel = bpp };
        if (pBits != 0 && width > 0 && height > 0)
        {
            int stride = bmp.WidthBytes;
            SetBitmapBits.WriteBitsToBitmap(bmp, pBits, stride * h);
        }
        bmp.Handle = E.Handles.Add(bmp);
        return bmp.Handle;
    }
}
