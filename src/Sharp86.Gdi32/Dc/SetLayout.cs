using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetLayout
{
    public static uint Call(uint hdc, uint layout)
    {
        var dc = GetDc(hdc);
        if (dc == null) return HGDI_ERROR;
        uint prev = dc.S.Layout;
        dc.S.Layout = layout;
        return prev;
    }
}
