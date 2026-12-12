using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetRgnBox
{
    public static int Call(uint hrgn, uint pRect)
    {
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (rgn == null) return RGN_ERROR;
        if (pRect != 0) WriteRect(pRect, rgn.Bounds);
        return rgn.Complexity;
    }
}
