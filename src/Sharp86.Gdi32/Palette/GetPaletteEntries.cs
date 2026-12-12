using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetPaletteEntries
{
    public static uint Call(uint hPal, uint start, uint count, uint pEntries)
    {
        var pal = E.Handles.Get<GdiPalette>(hPal);
        if (pal == null) return 0;
        if (pEntries == 0) return (uint)pal.Entries.Length;
        uint copied = 0;
        for (uint i = 0; i < count && start + i < (uint)pal.Entries.Length; i++)
        {
            M.Write32(pEntries + i * 4, pal.Entries[start + i]);
            copied++;
        }
        return copied;
    }
}
