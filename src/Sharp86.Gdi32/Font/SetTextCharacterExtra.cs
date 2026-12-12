using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetTextCharacterExtra
{
    public static int Call(uint hdc, int extra)
    {
        var dc = GetDc(hdc);
        if (dc == null) return unchecked((int)0x80000000);
        int prev = dc.S.TextCharExtra;
        dc.S.TextCharExtra = extra;
        return prev;
    }
}
