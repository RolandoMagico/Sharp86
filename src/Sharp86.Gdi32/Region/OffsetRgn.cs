using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class OffsetRgn
{
    public static int Call(uint hrgn, int x, int y)
    {
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (rgn == null) return RGN_ERROR;
        for (int i = 0; i < rgn.Rects.Count; i++)
            rgn.Rects[i] = rgn.Rects[i].Offset(x, y);
        return rgn.Complexity;
    }
}
