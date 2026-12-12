using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetPaletteEntries
{
    public static uint Call(uint hPal, uint start, uint count, uint pEntries)
    {
        var pal = E.Handles.Get<GdiPalette>(hPal);
        if (pal == null || pEntries == 0) return 0;
        uint updated = 0;
        for (uint i = 0; i < count && start + i < (uint)pal.Entries.Length; i++)
        {
            pal.Entries[start + i] = M.Read32(pEntries + i * 4) & 0x00FFFFFFu;
            updated++;
        }
        return updated;
    }
}
