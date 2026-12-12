using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateCompatibleBitmap
{
    public static uint Call(uint hdc, int cx, int cy)
    {
        var dc = GetDc(hdc);
        if (dc == null || cx < 0 || cy < 0) return 0;
        ushort bpp = dc.IsMemory ? dc.Surface.BitsPerPixel : (ushort)32;
        var bmp = new GdiBitmap { Width = Math.Max(1, cx), Height = Math.Max(1, cy), Planes = 1, BitsPerPixel = bpp };
        bmp.Handle = E.Handles.Add(bmp);
        return bmp.Handle;
    }
}
