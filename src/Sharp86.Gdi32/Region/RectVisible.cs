using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class RectVisible
{
    public static bool Call(uint hdc, uint pRect)
    {
        var dc = GetDc(hdc);
        if (dc == null || pRect == 0) return false;
        var r = ReadRect(pRect);
        var p0 = dc.LpToDp(r.Left, r.Top);
        var p1 = dc.LpToDp(r.Right, r.Bottom);
        var dev = new GdiRect(p0.X, p0.Y, p1.X, p1.Y).Normalized().Intersect(new(0, 0, dc.Surface.Width, dc.Surface.Height));
        if (dev.IsEmpty) return false;
        return dc.S.ClipRegion == null || dc.S.ClipRegion.IntersectsRect(dev);
    }
}
