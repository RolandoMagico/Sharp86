using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class ResizePalette
{
    public static bool Call(uint hPal, uint entries)
    {
        var pal = E.Handles.Get<GdiPalette>(hPal);
        if (pal == null) return false;
        Array.Resize(ref pal.Entries, (int)entries);
        return true;
    }
}
