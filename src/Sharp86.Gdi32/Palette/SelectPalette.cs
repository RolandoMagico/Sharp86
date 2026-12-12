using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SelectPalette
{
    public static uint Call(uint hdc, uint hPal, bool bForceBkgd)
    {
        var dc = GetDc(hdc);
        var pal = E.Handles.Get<GdiPalette>(hPal);
        if (dc == null || pal == null) return 0;
        uint old = dc.S.Palette.Handle;
        dc.S.Palette = pal;
        return old;
    }
}
