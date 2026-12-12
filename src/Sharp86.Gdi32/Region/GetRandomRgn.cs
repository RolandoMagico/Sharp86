using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetRandomRgn
{
    public static int Call(uint hdc, uint hrgn, int iNum)
    {
        var dc = GetDc(hdc);
        var dst = E.Handles.Get<GdiRegion>(hrgn);
        if (dc == null || dst == null) return -1;
        if (iNum == 1) return GetClipRgn.Call(hdc, hrgn); // CLIPRGN
        dst.Rects = [new(0, 0, dc.Surface.Width, dc.Surface.Height)];
        return 1;
    }
}
