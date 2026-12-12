using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class PtVisible
{
    public static bool Call(uint hdc, int x, int y)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        var dp = dc.LpToDp(x, y);
        return IsPointVisible(dc, dp.X, dp.Y);
    }
}
