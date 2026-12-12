using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateDIBitmap
{
    public const uint CBM_INIT = 4;

    public static uint Call(uint hdc, uint pbmih, uint initFlags, uint pBits, uint pbmi, uint usage)
    {
        if (!ReadDibHeader(pbmih, out var info)) return 0;
        var dc = GetDc(hdc);
        ushort bpp = dc?.IsMemory == true ? dc.Surface.BitsPerPixel : (ushort)32;
        var bmp = new GdiBitmap { Width = info.Width, Height = info.Height, Planes = 1, BitsPerPixel = bpp };
        if ((initFlags & CBM_INIT) != 0 && pBits != 0 && pbmi != 0)
        {
            var decoded = DecodeDibBits(dc, pbmi, pBits, out _);
            if (decoded != null) bmp.Pixels = decoded;
        }
        bmp.Handle = E.Handles.Add(bmp);
        return bmp.Handle;
    }
}
