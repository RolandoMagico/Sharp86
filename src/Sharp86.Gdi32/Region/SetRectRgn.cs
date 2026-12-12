using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SetRectRgn
{
    public static bool Call(uint hrgn, int l, int t, int r, int b)
    {
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (rgn == null) return false;
        var rect = new GdiRect(l, t, r, b).Normalized();
        rgn.Rects = rect.IsEmpty ? [] : [rect];
        return true;
    }
}
