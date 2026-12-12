using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class GetClipBox
{
    public static int Call(uint hdc, uint pRect)
    {
        var dc = GetDc(hdc);
        if (dc == null) return RGN_ERROR;
        var dev = dc.S.ClipRegion != null
            ? dc.S.ClipRegion.Bounds.Intersect(new(0, 0, dc.Surface.Width, dc.Surface.Height))
            : new GdiRect(0, 0, dc.Surface.Width, dc.Surface.Height);
        if (pRect != 0)
        {
            var p0 = dc.DpToLp(dev.Left, dev.Top);
            var p1 = dc.DpToLp(dev.Right, dev.Bottom);
            WriteRect(pRect, new GdiRect(p0.X, p0.Y, p1.X, p1.Y).Normalized());
        }
        return dev.IsEmpty ? NULLREGION : (dc.S.ClipRegion?.Complexity ?? SIMPLEREGION);
    }
}
