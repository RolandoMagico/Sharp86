using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetClipRgn
{
    public static int Call(uint hdc, uint hrgn)
    {
        var dc = GetDc(hdc);
        var dst = E.Handles.Get<GdiRegion>(hrgn);
        if (dc == null || dst == null) return -1;
        if (dc.S.ClipRegion == null) return 0;
        dst.Rects = [.. dc.S.ClipRegion.Rects];
        return 1;
    }
}
