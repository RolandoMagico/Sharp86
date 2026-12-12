using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetDIBColorTable
{
    public static uint Call(uint hdc, uint start, uint entries, uint pColors)
    {
        var dc = GetDc(hdc);
        if (dc == null || pColors == 0 || dc.Surface.BitsPerPixel > 8) return 0;
        int max = 1 << dc.Surface.BitsPerPixel;
        dc.Surface.DibPalette ??= new uint[max];
        uint updated = 0;
        for (uint i = 0; i < entries && start + i < (uint)dc.Surface.DibPalette.Length; i++)
        {
            dc.Surface.DibPalette[start + i] = 0xFF000000u | (M.Read32(pColors + i * 4) & 0x00FFFFFFu);
            updated++;
        }
        return updated;
    }
}
