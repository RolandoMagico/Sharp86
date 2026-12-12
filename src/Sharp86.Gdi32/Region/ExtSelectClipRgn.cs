using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class ExtSelectClipRgn
{
    public static int Call(uint hdc, uint hrgn, int mode)
    {
        var dc = GetDc(hdc);
        if (dc == null) return RGN_ERROR;
        if (hrgn == 0)
        {
            if (mode == RGN_COPY) { dc.S.ClipRegion = null; return SIMPLEREGION; }
            return RGN_ERROR;
        }
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (rgn == null) return RGN_ERROR;
        var cur = dc.S.ClipRegion ?? new GdiRegion([new(0, 0, dc.Surface.Width, dc.Surface.Height)]);
        dc.S.ClipRegion = mode == RGN_COPY ? rgn.Clone() : CombineRegions(cur, rgn, mode);
        return dc.S.ClipRegion.Complexity;
    }
}
