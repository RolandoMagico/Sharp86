using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class TextOutA
{
    public static bool Call(uint hdc, int x, int y, uint pStr, int c)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        return DrawExtTextOut(dc, x, y, 0, 0, ReadText(pStr, c, wide: false), 0);
    }
}
