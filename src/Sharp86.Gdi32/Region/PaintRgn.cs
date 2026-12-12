using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class PaintRgn
{
    public static bool Call(uint hdc, uint hrgn)
    {
        var dc = GetDc(hdc);
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (dc == null || rgn == null) return false;
        foreach (var r in rgn.Rects) FillRectDevice(dc, r);
        return true;
    }
}
