using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateDIBPatternBrushPt
{
    public static uint Call(uint pPackedDib, uint usage)
    {
        if (!ReadDibHeader(pPackedDib, out var info)) return 0;
        int palCount = info.BitCount <= 8 ? (info.ClrUsed != 0 ? (int)info.ClrUsed : (1 << info.BitCount)) : 0;
        int palEntrySize = usage == DIB_PAL_COLORS ? 2 : (info.IsCore ? 3 : 4);
        uint pBits = pPackedDib + (uint)info.HeaderSize + (uint)(palCount * palEntrySize);
        var pixels = DecodeDibBits(null, pPackedDib, pBits, out _);
        if (pixels == null) return 0;
        var bmp = new GdiBitmap { Width = info.Width, Height = info.Height, Planes = 1, BitsPerPixel = 32, Pixels = pixels };
        var brush = new GdiBrush { Style = BS_PATTERN, Pattern = bmp };
        brush.Handle = E.Handles.Add(brush);
        return brush.Handle;
    }
}
