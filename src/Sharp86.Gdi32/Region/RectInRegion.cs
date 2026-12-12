using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class RectInRegion
{
    public static bool Call(uint hrgn, uint pRect)
    {
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (rgn == null || pRect == 0) return false;
        return rgn.IntersectsRect(ReadRect(pRect).Normalized());
    }
}
