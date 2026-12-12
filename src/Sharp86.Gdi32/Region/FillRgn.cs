using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class FillRgn
{
    public static bool Call(uint hdc, uint hrgn, uint hbr)
    {
        var dc = GetDc(hdc);
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        var br = E.Handles.Get<GdiBrush>(hbr);
        if (dc == null || rgn == null || br == null) return false;
        var oldBrush = dc.S.Brush;
        dc.S.Brush = br;
        foreach (var r in rgn.Rects) FillRectDevice(dc, r);
        dc.S.Brush = oldBrush;
        return true;
    }
}
