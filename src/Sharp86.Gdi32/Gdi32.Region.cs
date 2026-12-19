using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>gdi32.dll: regions.</summary>
public static partial class Gdi32
{
    public static GdiRegion CombineRegions(GdiRegion? s1, GdiRegion? s2, int mode)
    {
        if (mode == RGN_COPY) return s1?.Clone() ?? new GdiRegion();
        if (s1 == null && s2 == null) return new GdiRegion();
        var r1 = s1?.Rects ?? [];
        var r2 = s2?.Rects ?? [];
        if (mode == RGN_AND && (r1.Count == 0 || r2.Count == 0)) return new GdiRegion();
        if (mode == RGN_DIFF && r1.Count == 0) return new GdiRegion();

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
            if (y0 >= y1) continue;
            var xs = new SortedSet<int>();
            foreach (var r in r1) if (r.Top <= y0 && r.Bottom >= y1)
{
    xs.Add(r.Left);
    xs.Add(r.Right);
}
            foreach (var r in r2) if (r.Top <= y0 && r.Bottom >= y1)
{
    xs.Add(r.Left);
    xs.Add(r.Right);
}
            int[] xArr = [.. xs];
            for (int xi = 0; xi + 1 < xArr.Length; xi++)
            {
                int x0 = xArr[xi], x1 = xArr[xi + 1];
                if (x0 >= x1) continue;
                bool in1 = false, in2 = false;
                for (int k = 0; k < r1.Count; k++)
                    if (r1[k].Top <= y0 && r1[k].Bottom >= y1 && r1[k].Left <= x0 && r1[k].Right >= x1)
                    {
                        in1 = true;
                        break;
                    }
                for (int k = 0; k < r2.Count; k++)
                    if (r2[k].Top <= y0 && r2[k].Bottom >= y1 && r2[k].Left <= x0 && r2[k].Right >= x1)
                    {
                        in2 = true;
                        break;
                    }
                bool take = mode switch
                {
                    RGN_AND => in1 && in2,
                    RGN_OR => in1 || in2,
                    RGN_XOR => in1 ^ in2,
                    RGN_DIFF => in1 && !in2,
                    _ => false,
                };
                if (!take) continue;
                if (outRects.Count > 0 && outRects[^1].Top == y0 && outRects[^1].Bottom == y1 && outRects[^1].Right == x0)
                    outRects[^1] = outRects[^1] with { Right = x1 };
                else
                    outRects.Add(new(x0, y0, x1, y1));
            }
        }
        return MergeVerticalBands(outRects);
    }

    static GdiRegion MergeVerticalBands(List<GdiRect> rects)
    {
        if (rects.Count <= 1) return new GdiRegion(rects);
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
                if (result[i].Bottom < r.Top) break;
            }
            if (match >= 0) result[match] = result[match] with { Bottom = r.Bottom };
            else result.Add(r);
        }
        return new GdiRegion(result);
    }

    public static GdiRegion RasterizeScanlineRegion(int y0, int y1, Func<int, IEnumerable<(int x0, int x1)>> spansForRow)
    {
        var list = new List<GdiRect>();
        for (int y = y0; y < y1; y++)
            foreach (var (sx0, sx1) in spansForRow(y))
                if (sx0 < sx1) list.Add(new(sx0, y, sx1, y + 1));
        return MergeVerticalBands(list);
    }

    public static uint RasterizeContours(GdiPoint[][] contours, int fillMode)
    {
        int minY = int.MaxValue, maxY = int.MinValue;
        foreach (var c in contours)
            foreach (var p in c)
            {
                if (p.Y < minY) minY = p.Y;
                if (p.Y > maxY) maxY = p.Y;
            }
        if (minY >= maxY)
        {
            var empty = new GdiRegion();
            empty.Handle = E.Handles.Add(empty);
            return empty.Handle;
        }

        var rgn = RasterizeScanlineRegion(minY, maxY, y =>
        {
            var edges = new List<(int x, int dir)>();
            foreach (var c in contours)
                for (int i = 0; i < c.Length; i++)
                {
                    var a = c[i];
                    var b = c[(i + 1) % c.Length];
                    if (a.Y == b.Y) continue;
                    int yMin = Math.Min(a.Y, b.Y), yMax = Math.Max(a.Y, b.Y);
                    if (y < yMin || y >= yMax) continue;
                    int ix = (int)Math.Round(a.X + (double)(y - a.Y) * (b.X - a.X) / (b.Y - a.Y));
                    edges.Add((ix, a.Y < b.Y ? 1 : -1));
                }
            edges.Sort((u, v) => u.x.CompareTo(v.x));
            var spans = new List<(int, int)>();
            if (fillMode == ALTERNATE)
            {
                for (int i = 0; i + 1 < edges.Count; i += 2)
                    if (edges[i].x < edges[i + 1].x) spans.Add((edges[i].x, edges[i + 1].x));
            }
            else
            {
                int w = 0;
                for (int i = 0; i + 1 < edges.Count; i++)
                {
                    w += edges[i].dir;
                    if (w != 0 && edges[i].x < edges[i + 1].x) spans.Add((edges[i].x, edges[i + 1].x));
                }
            }
            return spans;
        });
        rgn.Handle = E.Handles.Add(rgn);
        return rgn.Handle;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static int CombineRgn(uint hrgnDst, uint hrgnSrc1, uint hrgnSrc2, int mode)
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

    [Export]
    public static uint CreateEllipticRgn(int x1, int y1, int x2, int y2)
    {
        var r = new GdiRect(x1, y1, x2, y2).Normalized();
        GdiRegion rgn;
        if (r.IsEmpty) rgn = new GdiRegion();
        else
        {
            double cx = (r.Left + r.Right) * 0.5, cy = (r.Top + r.Bottom) * 0.5;
            double rx = r.Width * 0.5, ry = r.Height * 0.5;
            rgn = RasterizeScanlineRegion(r.Top, r.Bottom, y =>
            {
                double dy = (y + 0.5 - cy) / ry;
                if (dy * dy >= 1.0) return [];
                double dx = rx * Math.Sqrt(1.0 - dy * dy);
                return [((int)Math.Ceiling(cx - dx), (int)Math.Floor(cx + dx + 0.5))];
            });
        }
        rgn.Handle = E.Handles.Add(rgn);
        return rgn.Handle;
    }

    [Export]
    public static uint CreateEllipticRgnIndirect(uint pRect)
    {
        if (pRect == 0) return 0;
        var r = ReadRect(pRect);
        return CreateEllipticRgn(r.Left, r.Top, r.Right, r.Bottom);
    }

    [Export]
    public static uint CreatePolygonRgn(uint pPts, int cPoints, int fillMode)
    {
        if (pPts == 0 || cPoints < 3) return 0;
        var poly = new GdiPoint[cPoints];
        for (int i = 0; i < cPoints; i++) poly[i] = ReadPoint(pPts + (uint)i * 8);
        return RasterizeContours([poly], fillMode);
    }

    [Export]
    public static uint CreatePolyPolygonRgn(uint pPts, uint pCounts, int cPolys, int fillMode)
    {
        if (pPts == 0 || pCounts == 0 || cPolys <= 0) return 0;
        var contours = new GdiPoint[cPolys][];
        uint off = 0;
        for (int p = 0; p < cPolys; p++)
        {
            int n = Math.Max(0, (int)M.Read32(pCounts + (uint)p * 4));
            contours[p] = new GdiPoint[n];
            for (int i = 0; i < n; i++) contours[p][i] = ReadPoint(pPts + (off + (uint)i) * 8);
            off += (uint)n;
        }
        return RasterizeContours(contours, fillMode);
    }

    [Export]
    public static uint CreateRectRgn(int x1, int y1, int x2, int y2)
    {
        var r = new GdiRect(x1, y1, x2, y2).Normalized();
        var rgn = r.IsEmpty ? new GdiRegion() : new GdiRegion([r]);
        rgn.Handle = E.Handles.Add(rgn);
        return rgn.Handle;
    }

    [Export]
    public static uint CreateRectRgnIndirect(uint pRect)
    {
        if (pRect == 0) return 0;
        var r = ReadRect(pRect);
        return CreateRectRgn(r.Left, r.Top, r.Right, r.Bottom);
    }

    [Export]
    public static uint CreateRoundRectRgn(int x1, int y1, int x2, int y2, int w, int h)
    {
        var r = new GdiRect(x1, y1, x2, y2).Normalized();
        GdiRegion rgn;
        if (r.IsEmpty) rgn = new GdiRegion();
        else
        {
            double rx = Math.Clamp(Math.Abs(w) * 0.5, 0, r.Width * 0.5);
            double ry = Math.Clamp(Math.Abs(h) * 0.5, 0, r.Height * 0.5);
            if (rx < 1 || ry < 1) rgn = new GdiRegion([r]);
            else
            {
                rgn = RasterizeScanlineRegion(r.Top, r.Bottom, y =>
                {
                    double py = y + 0.5;
                    double inset = 0;
                    if (py < r.Top + ry)
                    {
                        double dy = (r.Top + ry - py) / ry;
                        inset = rx * (1.0 - Math.Sqrt(Math.Max(0, 1.0 - dy * dy)));
                    }
                    else if (py > r.Bottom - ry)
                    {
                        double dy = (py - (r.Bottom - ry)) / ry;
                        inset = rx * (1.0 - Math.Sqrt(Math.Max(0, 1.0 - dy * dy)));
                    }
                    return [((int)Math.Round(r.Left + inset), (int)Math.Round(r.Right - inset))];
                });
            }
        }
        rgn.Handle = E.Handles.Add(rgn);
        return rgn.Handle;
    }

    [Export]
    public static bool EqualRgn(uint h1, uint h2)
    {
        var r1 = E.Handles.Get<GdiRegion>(h1);
        var r2 = E.Handles.Get<GdiRegion>(h2);
        if (r1 == null || r2 == null) return false;
        return CombineRegions(r1, r2, RGN_XOR).Rects.Count == 0;
    }

    [Export]
    public static uint ExtCreateRegion(uint lpXform, uint nCount, uint lpRgnData)
    {
        if (lpRgnData == 0 || nCount < 32) return 0;
        uint count = M.Read32(lpRgnData + 8);
        var rects = new List<GdiRect>((int)count);
        for (uint i = 0; i < count && 32 + (i + 1) * 16 <= nCount; i++)
        {
            var r = ReadRect(lpRgnData + 32 + i * 16).Normalized();
            if (!r.IsEmpty) rects.Add(r);
        }
        var rgn = new GdiRegion(rects);
        rgn.Handle = E.Handles.Add(rgn);
        return rgn.Handle;
    }

    [Export]
    public static bool FillRgn(uint hdc, uint hrgn, uint hbr)
    {
        var dc = GetDc(hdc);
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        var br = E.Handles.Get<GdiBrush>(hbr);
        if (dc == null || rgn == null || br == null) return false;
        var oldBrush = dc.S.Brush;
        dc.S.Brush = br;
        foreach (var r in rgn.Rects) FillRectDevice(dc, r);
        dc.S.Brush = oldBrush;
        return true;
    }

    [Export]
    public static bool FrameRgn(uint hdc, uint hrgn, uint hbr, int w, int h)
    {
        var dc = GetDc(hdc);
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        var br = E.Handles.Get<GdiBrush>(hbr);
        if (dc == null || rgn == null || br == null || w < 0 || h < 0) return false;
        var oldBrush = dc.S.Brush;
        dc.S.Brush = br;
        var b = rgn.Bounds;
        for (int y = b.Top; y < b.Bottom; y++)
            for (int x = b.Left; x < b.Right; x++)
            {
                if (!rgn.ContainsPoint(x, y)) continue;
                bool edge = !rgn.ContainsPoint(x - w, y) || !rgn.ContainsPoint(x + w, y)
                         || !rgn.ContainsPoint(x, y - h) || !rgn.ContainsPoint(x, y + h);
                if (edge && IsPointVisible(dc, x, y) && SampleBrush(dc, x, y, out uint col))
                    PutPixelRaw(dc, x, y, col, useRop2: true);
            }
        dc.S.Brush = oldBrush;
        return true;
    }

    [Export]
    public static uint GetRegionData(uint hrgn, uint count, uint pRgnData)
    {
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (rgn == null) return 0;
        uint need = 32 + (uint)rgn.Rects.Count * 16;
        if (pRgnData == 0) return need;
        if (count < need) return 0;
        M.Write32(pRgnData + 0, 32);
        M.Write32(pRgnData + 4, 1); // RDH_RECTANGLES
        M.Write32(pRgnData + 8, (uint)rgn.Rects.Count);
        M.Write32(pRgnData + 12, (uint)rgn.Rects.Count * 16);
        WriteRect(pRgnData + 16, rgn.Bounds);
        for (int i = 0; i < rgn.Rects.Count; i++)
            WriteRect(pRgnData + 32 + (uint)i * 16, rgn.Rects[i]);
        return need;
    }

    [Export]
    public static int GetRgnBox(uint hrgn, uint pRect)
    {
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (rgn == null) return RGN_ERROR;
        if (pRect != 0) WriteRect(pRect, rgn.Bounds);
        return rgn.Complexity;
    }

    [Export]
    public static bool InvertRgn(uint hdc, uint hrgn)
    {
        var dc = GetDc(hdc);
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (dc == null || rgn == null) return false;
        foreach (var r in rgn.Rects)
        {
            var clamped = r.Intersect(new(0, 0, dc.Surface.Width, dc.Surface.Height));
            for (int y = clamped.Top; y < clamped.Bottom; y++)
                for (int x = clamped.Left; x < clamped.Right; x++)
                    if (IsPointVisible(dc, x, y))
                        dc.Surface.SetPixelBgra(x, y, 0xFF000000u | (~dc.Surface.GetPixelBgra(x, y) & 0x00FFFFFFu));
        }
        return true;
    }

    [Export]
    public static int OffsetRgn(uint hrgn, int x, int y)
    {
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (rgn == null) return RGN_ERROR;
        for (int i = 0; i < rgn.Rects.Count; i++)
            rgn.Rects[i] = rgn.Rects[i].Offset(x, y);
        return rgn.Complexity;
    }

    [Export]
    public static bool PaintRgn(uint hdc, uint hrgn)
    {
        var dc = GetDc(hdc);
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (dc == null || rgn == null) return false;
        foreach (var r in rgn.Rects) FillRectDevice(dc, r);
        return true;
    }

    [Export]
    public static bool PtInRegion(uint hrgn, int x, int y) => E.Handles.Get<GdiRegion>(hrgn)?.ContainsPoint(x, y) ?? false;

    [Export]
    public static bool RectInRegion(uint hrgn, uint pRect)
    {
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (rgn == null || pRect == 0) return false;
        return rgn.IntersectsRect(ReadRect(pRect).Normalized());
    }

    [Export]
    public static bool SetRectRgn(uint hrgn, int l, int t, int r, int b)
    {
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (rgn == null) return false;
        var rect = new GdiRect(l, t, r, b).Normalized();
        rgn.Rects = rect.IsEmpty ? [] : [rect];
        return true;
    }
}
