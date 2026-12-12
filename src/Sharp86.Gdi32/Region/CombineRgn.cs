using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CombineRgn
{
    public static int Call(uint hrgnDst, uint hrgnSrc1, uint hrgnSrc2, int mode)
    {
        var dst = E.Handles.Get<GdiRegion>(hrgnDst);
        var s1 = E.Handles.Get<GdiRegion>(hrgnSrc1);
        var s2 = hrgnSrc2 != 0 ? E.Handles.Get<GdiRegion>(hrgnSrc2) : null;
        if (dst == null || s1 == null) return RGN_ERROR;
        if (mode != RGN_COPY && s2 == null) return RGN_ERROR;
        var combined = CombineRegions(s1, s2, mode);
        dst.Rects = combined.Rects;
        return dst.Complexity;
    }
}
