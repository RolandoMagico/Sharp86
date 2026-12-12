using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class PatBlt
{
    public static bool Call(uint hdc, int x, int y, int w, int h, uint rop)
    {
        var dst = GetDc(hdc);
        if (dst == null) return false;
        var d0 = dst.LpToDp(x, y);
        var d1 = dst.LpToDp(x + w, y + h);
        StretchBlitRect(dst, d0.X, d0.Y, d1.X - d0.X, d1.Y - d0.Y, null, 0, 0, 0, 0, rop);
        return true;
    }
}
