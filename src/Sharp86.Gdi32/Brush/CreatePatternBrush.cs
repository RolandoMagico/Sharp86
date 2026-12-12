using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreatePatternBrush
{
    public static uint Call(uint hbm)
    {
        var bmp = E.Handles.Get<GdiBitmap>(hbm);
        if (bmp == null) return 0;
        var copy = new GdiBitmap { Width = bmp.Width, Height = bmp.Height, Planes = bmp.Planes, BitsPerPixel = bmp.BitsPerPixel };
        var px = copy.EnsurePixels();
        for (int y = 0; y < bmp.Height; y++)
            for (int x = 0; x < bmp.Width; x++)
                px[y * bmp.Width + x] = bmp.GetPixelBgra(x, y);
        var brush = new GdiBrush { Style = BS_PATTERN, Pattern = copy };
        brush.Handle = E.Handles.Add(brush);
        return brush.Handle;
    }
}
