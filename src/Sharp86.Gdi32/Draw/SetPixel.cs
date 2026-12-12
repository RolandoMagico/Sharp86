using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetPixel
{
    public static uint Call(uint hdc, int x, int y, uint color)
    {
        var dc = GetDc(hdc);
        if (dc == null) return CLR_INVALID;
        var dp = dc.LpToDp(x, y);
        if (!IsPointVisible(dc, dp.X, dp.Y)) return CLR_INVALID;
        uint bgra = ColorRefToBgra(color);
        dc.Surface.SetPixelBgra(dp.X, dp.Y, bgra);
        return BgraToColorRef(dc.Surface.GetPixelBgra(dp.X, dp.Y));
    }
}
