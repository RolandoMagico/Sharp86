using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class IntersectClipRect
{
    public static int Call(uint hdc, int l, int t, int r, int b)
    {
        var dc = GetDc(hdc);
        if (dc == null) return RGN_ERROR;
        var p0 = dc.LpToDp(l, t);
        var p1 = dc.LpToDp(r, b);
        var rect = new GdiRect(p0.X, p0.Y, p1.X, p1.Y).Normalized();
        var cur = dc.S.ClipRegion ?? new GdiRegion([new(0, 0, dc.Surface.Width, dc.Surface.Height)]);
        dc.S.ClipRegion = CombineRegions(cur, rect.IsEmpty ? new GdiRegion() : new GdiRegion([rect]), RGN_AND);
        return dc.S.ClipRegion.Complexity;
    }
}
