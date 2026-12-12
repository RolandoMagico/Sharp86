using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetPolyFillMode
{
    public static int Call(uint hdc, int mode)
    {
        var dc = GetDc(hdc);
        if (dc == null || mode is not (ALTERNATE or WINDING)) return 0;
        int prev = dc.S.PolyFillMode;
        dc.S.PolyFillMode = mode;
        return prev;
    }
}
