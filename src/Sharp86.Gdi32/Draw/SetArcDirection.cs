using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetArcDirection
{
    public static int Call(uint hdc, int dir)
    {
        var dc = GetDc(hdc);
        if (dc == null || dir is not (AD_COUNTERCLOCKWISE or AD_CLOCKWISE)) return 0;
        int prev = dc.S.ArcDirection;
        dc.S.ArcDirection = dir;
        return prev;
    }
}
