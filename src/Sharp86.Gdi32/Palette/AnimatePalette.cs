using Sharp86.Runtime;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class AnimatePalette
{
    public static bool Call(uint hPal, uint start, uint count, uint pEntries) =>
        SetPaletteEntries.Call(hPal, start, count, pEntries) > 0;
}
