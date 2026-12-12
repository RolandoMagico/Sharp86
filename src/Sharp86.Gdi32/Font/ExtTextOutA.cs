using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class ExtTextOutA
{
    public static bool Call(uint hdc, int x, int y, uint options, uint pRect, uint pStr, uint c, uint pDx)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        return DrawExtTextOut(dc, x, y, options, pRect, ReadText(pStr, (int)c, wide: false), pDx);
    }
}
