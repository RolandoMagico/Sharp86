using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class PolyTextOutA
{
    public static bool Call(uint hdc, uint ppt, int nstrings) => PolyTextOutImpl(hdc, ppt, nstrings, wide: false);

    public static bool PolyTextOutImpl(uint hdc, uint ppt, int nstrings, bool wide)
    {
        var dc = GetDc(hdc);
        if (dc == null || ppt == 0 || nstrings < 0) return false;
        // POLYTEXTA/W is 40 bytes on 32-bit x86
        for (int i = 0; i < nstrings; i++)
        {
            uint p = ppt + (uint)i * 40;
            int x = (int)M.Read32(p + 0);
            int y = (int)M.Read32(p + 4);
            uint n = M.Read32(p + 8);
            uint lpstr = M.Read32(p + 12);
            uint flags = M.Read32(p + 16);
            uint pdx = M.Read32(p + 36);
            DrawExtTextOut(dc, x, y, flags, p + 20, ReadText(lpstr, (int)n, wide), pdx);
        }
        return true;
    }
}
