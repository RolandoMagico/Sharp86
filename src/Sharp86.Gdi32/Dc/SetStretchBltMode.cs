using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetStretchBltMode
{
    public static int Call(uint hdc, int mode)
    {
        var dc = GetDc(hdc);
        if (dc == null || mode < 1 || mode > 4) return 0;
        int prev = dc.S.StretchBltMode;
        dc.S.StretchBltMode = mode;
        return prev;
    }
}
