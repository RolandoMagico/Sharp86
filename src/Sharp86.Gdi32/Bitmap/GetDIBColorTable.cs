using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetDIBColorTable
{
    public static uint Call(uint hdc, uint start, uint entries, uint pColors)
    {
        var dc = GetDc(hdc);
        if (dc == null || pColors == 0) return 0;
        var pal = dc.Surface.DibPalette;
        if (pal == null) return 0;
        uint copied = 0;
        for (uint i = 0; i < entries && start + i < (uint)pal.Length; i++)
        {
            M.Write32(pColors + i * 4, pal[start + i] & 0x00FFFFFFu);
            copied++;
        }
        return copied;
    }
}
