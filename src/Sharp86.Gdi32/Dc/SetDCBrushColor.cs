using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetDCBrushColor
{
    public static uint Call(uint hdc, uint color)
    {
        var dc = GetDc(hdc);
        if (dc == null) return CLR_INVALID;
        uint prev = dc.S.DcBrushColor;
        dc.S.DcBrushColor = color & 0x00FFFFFFu;
        return prev;
    }
}
