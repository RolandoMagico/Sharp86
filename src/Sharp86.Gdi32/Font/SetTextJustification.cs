using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetTextJustification
{
    public static bool Call(uint hdc, int extra, int count)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        dc.S.TextBreakExtra = extra;
        dc.S.TextBreakCount = count;
        return true;
    }
}
