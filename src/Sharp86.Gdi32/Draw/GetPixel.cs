using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetPixel
{
    public static uint Call(uint hdc, int x, int y)
    {
        var dc = GetDc(hdc);
        if (dc == null) return CLR_INVALID;
        var dp = dc.LpToDp(x, y);
        if ((uint)dp.X >= (uint)dc.Surface.Width || (uint)dp.Y >= (uint)dc.Surface.Height) return CLR_INVALID;
        return BgraToColorRef(dc.Surface.GetPixelBgra(dp.X, dp.Y));
    }
}
