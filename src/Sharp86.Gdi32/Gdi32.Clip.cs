using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>gdi32.dll: clipping.</content>
public static partial class Gdi32
{
    public static bool IsPointVisible(GdiDc dc, int x, int y)
    {
        if ((uint)x >= (uint)dc.Surface.Width || (uint)y >= (uint)dc.Surface.Height)
        {
            return false;
        }

        return dc.S.ClipRegion == null || dc.S.ClipRegion.ContainsPoint(x, y);
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static int ExcludeClipRect(uint hdc, int l, int t, int r, int b)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return RGN_ERROR;
        }

        var p0 = dc.LpToDp(l, t);
        var p1 = dc.LpToDp(r, b);
        var rect = new GdiRect(p0.X, p0.Y, p1.X, p1.Y).Normalized();
        var cur = dc.S.ClipRegion ?? new GdiRegion([new(0, 0, dc.Surface.Width, dc.Surface.Height)]);
        dc.S.ClipRegion = CombineRegions(cur, rect.IsEmpty ? new GdiRegion() : new GdiRegion([rect]), RGN_DIFF);
        return dc.S.ClipRegion.Complexity;
    }

    [Export]
    public static int ExtSelectClipRgn(uint hdc, uint hrgn, int mode)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return RGN_ERROR;
        }

        if (hrgn == 0)
        {
            if (mode == RGN_COPY)
            {
                dc.S.ClipRegion = null;
                return SIMPLEREGION;
            }

            return RGN_ERROR;
        }

        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (rgn == null)
        {
            return RGN_ERROR;
        }

        var cur = dc.S.ClipRegion ?? new GdiRegion([new(0, 0, dc.Surface.Width, dc.Surface.Height)]);
        dc.S.ClipRegion = mode == RGN_COPY ? rgn.Clone() : CombineRegions(cur, rgn, mode);
        return dc.S.ClipRegion.Complexity;
    }

    [Export]
    public static int GetClipBox(uint hdc, uint pRect)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return RGN_ERROR;
        }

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

    [Export]
    public static int GetClipRgn(uint hdc, uint hrgn)
    {
        var dc = GetDc(hdc);
        var dst = E.Handles.Get<GdiRegion>(hrgn);
        if (dc == null || dst == null)
        {
            return -1;
        }

        if (dc.S.ClipRegion == null)
        {
            return 0;
        }

        dst.Rects = [.. dc.S.ClipRegion.Rects];
        return 1;
    }

    [Export]
    public static int GetRandomRgn(uint hdc, uint hrgn, int iNum)
    {
        var dc = GetDc(hdc);
        var dst = E.Handles.Get<GdiRegion>(hrgn);
        if (dc == null || dst == null)
        {
            return -1;
        }

        if (iNum == 1)
        {
            return GetClipRgn(hdc, hrgn); // CLIPRGN
        }

        dst.Rects = [new(0, 0, dc.Surface.Width, dc.Surface.Height)];
        return 1;
    }

    [Export]
    public static int IntersectClipRect(uint hdc, int l, int t, int r, int b)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return RGN_ERROR;
        }

        var p0 = dc.LpToDp(l, t);
        var p1 = dc.LpToDp(r, b);
        var rect = new GdiRect(p0.X, p0.Y, p1.X, p1.Y).Normalized();
        var cur = dc.S.ClipRegion ?? new GdiRegion([new(0, 0, dc.Surface.Width, dc.Surface.Height)]);
        dc.S.ClipRegion = CombineRegions(cur, rect.IsEmpty ? new GdiRegion() : new GdiRegion([rect]), RGN_AND);
        return dc.S.ClipRegion.Complexity;
    }

    [Export]
    public static int OffsetClipRgn(uint hdc, int x, int y)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return RGN_ERROR;
        }

        if (dc.S.ClipRegion == null)
        {
            return SIMPLEREGION;
        }

        for (int i = 0; i < dc.S.ClipRegion.Rects.Count; i++)
        {
            dc.S.ClipRegion.Rects[i] = dc.S.ClipRegion.Rects[i].Offset(x, y);
        }

        return dc.S.ClipRegion.Complexity;
    }

    [Export]
    public static bool PtVisible(uint hdc, int x, int y)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        var dp = dc.LpToDp(x, y);
        return IsPointVisible(dc, dp.X, dp.Y);
    }

    [Export]
    public static bool RectVisible(uint hdc, uint pRect)
    {
        var dc = GetDc(hdc);
        if (dc == null || pRect == 0)
        {
            return false;
        }

        var r = ReadRect(pRect);
        var p0 = dc.LpToDp(r.Left, r.Top);
        var p1 = dc.LpToDp(r.Right, r.Bottom);
        var dev = new GdiRect(p0.X, p0.Y, p1.X, p1.Y).Normalized().Intersect(new(0, 0, dc.Surface.Width, dc.Surface.Height));
        if (dev.IsEmpty)
        {
            return false;
        }

        return dc.S.ClipRegion == null || dc.S.ClipRegion.IntersectsRect(dev);
    }

    [Export]
    public static int SelectClipRgn(uint hdc, uint hrgn) => ExtSelectClipRgn(hdc, hrgn, RGN_COPY);
}
