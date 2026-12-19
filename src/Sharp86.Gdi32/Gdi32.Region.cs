using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>gdi32.dll: regions.</content>
public static partial class Gdi32
{
    public static GdiRegion CombineRegions(GdiRegion? s1, GdiRegion? s2, int mode)
    {
        if (mode == RGN_COPY)
        {
            return s1?.Clone() ?? new GdiRegion();
        }

        if (s1 == null && s2 == null)
        {
            return new GdiRegion();
        }

        var r1 = s1?.Rects ?? [];
        var r2 = s2?.Rects ?? [];
        if (mode == RGN_AND && (r1.Count == 0 || r2.Count == 0))
        {
            return new GdiRegion();
        }

        if (mode == RGN_DIFF && r1.Count == 0)
        {
            return new GdiRegion();
        }

        var ys = new SortedSet<int>();
        foreach (var r in r1)
        {
            ys.Add(r.Top);
            ys.Add(r.Bottom);
        }

        foreach (var r in r2)
        {
            ys.Add(r.Top);
            ys.Add(r.Bottom);
        }

        int[] yArr = [.. ys];
        var outRects = new List<GdiRect>();

        for (int yi = 0; yi + 1 < yArr.Length; yi++)
        {
            int y0 = yArr[yi], y1 = yArr[yi + 1];
            if (y0 >= y1)
            {
                continue;
            }

            var xs = new SortedSet<int>();
            foreach (var r in r1)
            {
                if (r.Top <= y0 && r.Bottom >= y1)
                {
                    xs.Add(r.Left);
                    xs.Add(r.Right);
                }
            }

            foreach (var r in r2)
            {
                if (r.Top <= y0 && r.Bottom >= y1)
                {
                    xs.Add(r.Left);
                    xs.Add(r.Right);
                }
            }

            int[] xArr = [.. xs];
            for (int xi = 0; xi + 1 < xArr.Length; xi++)
            {
                int x0 = xArr[xi], x1 = xArr[xi + 1];
                if (x0 >= x1)
                {
                    continue;
                }

                bool in1 = false, in2 = false;
                for (int k = 0; k < r1.Count; k++)
                {
                    if (r1[k].Top <= y0 && r1[k].Bottom >= y1 && r1[k].Left <= x0 && r1[k].Right >= x1)
                    {
                        in1 = true;
                        break;
                    }
                }

                for (int k = 0; k < r2.Count; k++)
                {
                    if (r2[k].Top <= y0 && r2[k].Bottom >= y1 && r2[k].Left <= x0 && r2[k].Right >= x1)
                    {
                        in2 = true;
                        break;
                    }
                }

                bool take = mode switch
                {
                    RGN_AND => in1 && in2,
                    RGN_OR => in1 || in2,
                    RGN_XOR => in1 ^ in2,
                    RGN_DIFF => in1 && !in2,
                    _ => false,
                };
                if (!take)
                {
                    continue;
                }

                if (outRects.Count > 0 && outRects[^1].Top == y0 && outRects[^1].Bottom == y1 && outRects[^1].Right == x0)
                {
                    outRects[^1] = outRects[^1] with { Right = x1 };
                }
                else
                {
                    outRects.Add(new(x0, y0, x1, y1));
                }
            }
        }

        return MergeVerticalBands(outRects);
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static int CombineRgn(uint hrgnDst, uint hrgnSrc1, uint hrgnSrc2, int mode)
    {
        var dst = E.Handles.Get<GdiRegion>(hrgnDst);
        var s1 = E.Handles.Get<GdiRegion>(hrgnSrc1);
        var s2 = hrgnSrc2 != 0 ? E.Handles.Get<GdiRegion>(hrgnSrc2) : null;
        if (dst == null || s1 == null)
        {
            return RGN_ERROR;
        }

        if (mode != RGN_COPY && s2 == null)
        {
            return RGN_ERROR;
        }

        var combined = CombineRegions(s1, s2, mode);
        dst.Rects = combined.Rects;
        return dst.Complexity;
    }

    [Export]
    public static bool EqualRgn(uint h1, uint h2)
    {
        var r1 = E.Handles.Get<GdiRegion>(h1);
        var r2 = E.Handles.Get<GdiRegion>(h2);
        if (r1 == null || r2 == null)
        {
            return false;
        }

        return CombineRegions(r1, r2, RGN_XOR).Rects.Count == 0;
    }

    [Export]
    public static bool FillRgn(uint hdc, uint hrgn, uint hbr)
    {
        var dc = GetDc(hdc);
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        var br = E.Handles.Get<GdiBrush>(hbr);
        if (dc == null || rgn == null || br == null)
        {
            return false;
        }

        var oldBrush = dc.S.Brush;
        dc.S.Brush = br;
        foreach (var r in rgn.Rects)
        {
            FillRectDevice(dc, r);
        }

        dc.S.Brush = oldBrush;
        return true;
    }

    [Export]
    public static bool FrameRgn(uint hdc, uint hrgn, uint hbr, int w, int h)
    {
        var dc = GetDc(hdc);
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        var br = E.Handles.Get<GdiBrush>(hbr);
        if (dc == null || rgn == null || br == null || w < 0 || h < 0)
        {
            return false;
        }

        var oldBrush = dc.S.Brush;
        dc.S.Brush = br;
        var b = rgn.Bounds;
        for (int y = b.Top; y < b.Bottom; y++)
        {
            for (int x = b.Left; x < b.Right; x++)
            {
                if (!rgn.ContainsPoint(x, y))
                {
                    continue;
                }

                bool edge = !rgn.ContainsPoint(x - w, y) || !rgn.ContainsPoint(x + w, y)
                         || !rgn.ContainsPoint(x, y - h) || !rgn.ContainsPoint(x, y + h);
                if (edge && IsPointVisible(dc, x, y) && SampleBrush(dc, x, y, out uint col))
                {
                    PutPixelRaw(dc, x, y, col, useRop2: true);
                }
            }
        }

        dc.S.Brush = oldBrush;
        return true;
    }

    [Export]
    public static uint GetRegionData(uint hrgn, uint count, uint pRgnData)
    {
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (rgn == null)
        {
            return 0;
        }

        uint need = 32 + ((uint)rgn.Rects.Count * 16);
        if (pRgnData == 0)
        {
            return need;
        }

        if (count < need)
        {
            return 0;
        }

        M.Write32(pRgnData + 0, 32);
        M.Write32(pRgnData + 4, 1); // RDH_RECTANGLES
        M.Write32(pRgnData + 8, (uint)rgn.Rects.Count);
        M.Write32(pRgnData + 12, (uint)rgn.Rects.Count * 16);
        WriteRect(pRgnData + 16, rgn.Bounds);
        for (int i = 0; i < rgn.Rects.Count; i++)
        {
            WriteRect(pRgnData + 32 + ((uint)i * 16), rgn.Rects[i]);
        }

        return need;
    }

    [Export]
    public static int GetRgnBox(uint hrgn, uint pRect)
    {
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (rgn == null)
        {
            return RGN_ERROR;
        }

        if (pRect != 0)
        {
            WriteRect(pRect, rgn.Bounds);
        }

        return rgn.Complexity;
    }

    [Export]
    public static bool InvertRgn(uint hdc, uint hrgn)
    {
        var dc = GetDc(hdc);
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (dc == null || rgn == null)
        {
            return false;
        }

        foreach (var r in rgn.Rects)
        {
            var clamped = r.Intersect(new(0, 0, dc.Surface.Width, dc.Surface.Height));
            for (int y = clamped.Top; y < clamped.Bottom; y++)
            {
                for (int x = clamped.Left; x < clamped.Right; x++)
                {
                    if (IsPointVisible(dc, x, y))
                    {
                        dc.Surface.SetPixelBgra(x, y, 0xFF000000u | (~dc.Surface.GetPixelBgra(x, y) & 0x00FFFFFFu));
                    }
                }
            }
        }

        return true;
    }

    [Export]
    public static int OffsetRgn(uint hrgn, int x, int y)
    {
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (rgn == null)
        {
            return RGN_ERROR;
        }

        for (int i = 0; i < rgn.Rects.Count; i++)
        {
            rgn.Rects[i] = rgn.Rects[i].Offset(x, y);
        }

        return rgn.Complexity;
    }

    [Export]
    public static bool PaintRgn(uint hdc, uint hrgn)
    {
        var dc = GetDc(hdc);
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (dc == null || rgn == null)
        {
            return false;
        }

        foreach (var r in rgn.Rects)
        {
            FillRectDevice(dc, r);
        }

        return true;
    }

    [Export]
    public static bool PtInRegion(uint hrgn, int x, int y) => E.Handles.Get<GdiRegion>(hrgn)?.ContainsPoint(x, y) ?? false;

    [Export]
    public static bool RectInRegion(uint hrgn, uint pRect)
    {
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (rgn == null || pRect == 0)
        {
            return false;
        }

        return rgn.IntersectsRect(ReadRect(pRect).Normalized());
    }

    [Export]
    public static bool SetRectRgn(uint hrgn, int l, int t, int r, int b)
    {
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (rgn == null)
        {
            return false;
        }

        var rect = new GdiRect(l, t, r, b).Normalized();
        rgn.Rects = rect.IsEmpty ? [] : [rect];
        return true;
    }

    // ------------------------------------------------------------------ private helpers

    private static GdiRegion MergeVerticalBands(List<GdiRect> rects)
    {
        if (rects.Count <= 1)
        {
            return new GdiRegion(rects);
        }

        var result = new List<GdiRect>(rects.Count);
        foreach (var r in rects)
        {
            int match = -1;
            for (int i = result.Count - 1; i >= 0; i--)
            {
                if (result[i].Bottom == r.Top && result[i].Left == r.Left && result[i].Right == r.Right)
                {
                    match = i;
                    break;
                }

                if (result[i].Bottom < r.Top)
                {
                    break;
                }
            }

            if (match >= 0)
            {
                result[match] = result[match] with { Bottom = r.Bottom };
            }
            else
            {
                result.Add(r);
            }
        }

        return new GdiRegion(result);
    }
}
