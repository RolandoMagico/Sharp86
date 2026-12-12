using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetTextExtentPoint32A
{
    public static bool Call(uint hdc, uint pStr, int c, uint psz)
    {
        var dc = GetDc(hdc);
        if (dc == null || psz == 0) return false;
        var (cx, cy) = MeasureText(dc, ReadText(pStr, c, wide: false));
        WriteSize(psz, cx, cy);
        return true;
    }
}
