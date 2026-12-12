using static Sharp86.Api.W;

namespace Sharp86.Gdi32;

public static partial class Gdi32Shared
{
    // ------------------------------------------------------------------ Clipping & Pixel output

    public static bool IsPointVisible(GdiDc dc, int x, int y)
    {
        if ((uint)x >= (uint)dc.Surface.Width || (uint)y >= (uint)dc.Surface.Height) return false;
        return dc.S.ClipRegion == null || dc.S.ClipRegion.ContainsPoint(x, y);
    }

    public static uint ApplyRop2(int rop2, uint pen, uint dst)
    {
        uint p = pen & 0x00FFFFFFu, d = dst & 0x00FFFFFFu;
        uint r = rop2 switch
        {
            R2_BLACK => 0u,
            R2_NOTMERGEPEN => ~(d | p),
            R2_MASKNOTPEN => d & ~p,
            R2_NOTCOPYPEN => ~p,
            R2_MASKPENNOT => p & ~d,
            R2_NOT => ~d,
            R2_XORPEN => d ^ p,
            R2_NOTMASKPEN => ~(d & p),
            R2_MASKPEN => d & p,
            R2_NOTXORPEN => ~(d ^ p),
            R2_NOP => d,
            R2_MERGENOTPEN => d | ~p,
            R2_COPYPEN => p,
            R2_MERGEPENNOT => p | ~d,
            R2_MERGEPEN => d | p,
            R2_WHITE => 0x00FFFFFFu,
            _ => p,
        };
        return 0xFF000000u | (r & 0x00FFFFFFu);
    }

    /// <summary>
    /// Evaluates any Win32 ternary ROP3 (where (rop >> 16) &amp; 0xFF is the 8-bit truth table over P, S, D).
    /// </summary>
    public static uint ApplyRop3(uint rop, uint pat, uint src, uint dst)
    {
        byte table = (byte)(rop >> 16);
        if (table == 0xCC) return src;
        if (table == 0xF0) return pat;
        if (table == 0x00) return 0xFF000000u;
        if (table == 0xFF) return 0xFFFFFFFFu;
        if (table == 0x55) return 0xFF000000u | (~dst & 0x00FFFFFFu);
        if (table == 0x5A) return 0xFF000000u | ((pat ^ dst) & 0x00FFFFFFu);
        if (table == 0x66) return 0xFF000000u | ((src ^ dst) & 0x00FFFFFFu);
        if (table == 0x88) return 0xFF000000u | (src & dst & 0x00FFFFFFu);
        if (table == 0xEE) return 0xFF000000u | ((src | dst) & 0x00FFFFFFu);
        if (table == 0x33) return 0xFF000000u | (~src & 0x00FFFFFFu);

        uint p = pat & 0x00FFFFFFu, s = src & 0x00FFFFFFu, d = dst & 0x00FFFFFFu;
        uint res = 0;
        if ((table & 0x01) != 0) res |= ~p & ~s & ~d;
        if ((table & 0x02) != 0) res |= ~p & ~s & d;
        if ((table & 0x04) != 0) res |= ~p & s & ~d;
        if ((table & 0x08) != 0) res |= ~p & s & d;
        if ((table & 0x10) != 0) res |= p & ~s & ~d;
        if ((table & 0x20) != 0) res |= p & ~s & d;
        if ((table & 0x40) != 0) res |= p & s & ~d;
        if ((table & 0x80) != 0) res |= p & s & d;
        return 0xFF000000u | (res & 0x00FFFFFFu);
    }

    static readonly byte[,] HatchPatterns =
    {
        { 0x00, 0x00, 0x00, 0xFF, 0x00, 0x00, 0x00, 0x00 }, // HS_HORIZONTAL
        { 0x08, 0x08, 0x08, 0x08, 0x08, 0x08, 0x08, 0x08 }, // HS_VERTICAL
        { 0x80, 0x40, 0x20, 0x10, 0x08, 0x04, 0x02, 0x01 }, // HS_FDIAGONAL
        { 0x01, 0x02, 0x04, 0x08, 0x10, 0x20, 0x40, 0x80 }, // HS_BDIAGONAL
        { 0x08, 0x08, 0x08, 0xFF, 0x08, 0x08, 0x08, 0x08 }, // HS_CROSS
        { 0x81, 0x42, 0x24, 0x18, 0x18, 0x24, 0x42, 0x81 }, // HS_DIAGCROSS
    };

    public static bool SampleBrush(GdiDc dc, int x, int y, out uint bgra)
    {
        var b = dc.S.Brush;
        if (b.IsNull) { bgra = 0; return false; }
        if (b.Style == BS_PATTERN && b.Pattern != null && b.Pattern.Width > 0 && b.Pattern.Height > 0)
        {
            int px = ((x - dc.S.BrushOrgX) % b.Pattern.Width + b.Pattern.Width) % b.Pattern.Width;
            int py = ((y - dc.S.BrushOrgY) % b.Pattern.Height + b.Pattern.Height) % b.Pattern.Height;
            bgra = b.Pattern.GetPixelBgra(px, py);
            if (b.Pattern.BitsPerPixel == 1)
                bgra = (bgra & 0xFFFFFF) == 0 ? ColorRefToBgra(dc.S.TextColor) : ColorRefToBgra(dc.S.BkColor);
            return true;
        }
        if (b.Style == BS_HATCHED && b.Hatch < 6)
        {
            int hx = ((x - dc.S.BrushOrgX) & 7);
            int hy = ((y - dc.S.BrushOrgY) & 7);
            bool bit = (HatchPatterns[b.Hatch, hy] & (0x80 >> hx)) != 0;
            if (!bit)
            {
                if (dc.S.BkMode == TRANSPARENT) { bgra = 0; return false; }
                bgra = ColorRefToBgra(dc.S.BkColor);
                return true;
            }
        }
        bgra = ColorRefToBgra(dc.ResolveBrushColor());
        return true;
    }

    public static void PutPixelRaw(GdiDc dc, int x, int y, uint bgra, bool useRop2)
    {
        if (!IsPointVisible(dc, x, y)) return;
        if (useRop2 && dc.S.Rop2 != R2_COPYPEN)
            bgra = ApplyRop2(dc.S.Rop2, bgra, dc.Surface.GetPixelBgra(x, y));
        dc.Surface.SetPixelBgra(x, y, bgra);
    }

    public static void FillRectDevice(GdiDc dc, GdiRect r)
    {
        if (dc.S.Brush.IsNull) return;
        r = r.Normalized().Intersect(new(0, 0, dc.Surface.Width, dc.Surface.Height));
        if (r.IsEmpty) return;
        for (int y = r.Top; y < r.Bottom; y++)
            for (int x = r.Left; x < r.Right; x++)
                if (IsPointVisible(dc, x, y) && SampleBrush(dc, x, y, out uint c))
                    PutPixelRaw(dc, x, y, c, useRop2: true);
    }

    // ------------------------------------------------------------------ Line & Shape Rasterization

    static bool PenDashBit(uint style, int step) => (style & PS_STYLE_MASK) switch
    {
        PS_DASH => (step % 12) < 8,
        PS_DOT => (step % 4) < 2,
        PS_DASHDOT => (step % 16) switch { < 8 => true, < 10 => false, < 12 => true, _ => false },
        PS_DASHDOTDOT => (step % 20) switch { < 8 => true, < 10 => false, < 12 => true, < 14 => false, < 16 => true, _ => false },
        PS_ALTERNATE => (step & 1) == 0,
        _ => true,
    };

    public static void DrawLineDevice(GdiDc dc, int x0, int y0, int x1, int y1, bool skipLast = false)
    {
        var pen = dc.S.Pen;
        if (pen.IsNull) return;
        uint color = ColorRefToBgra(dc.ResolvePenColor());
        int w = Math.Max(1, pen.Width);
        int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        int step = 0;

        while (true)
        {
            if (skipLast && x0 == x1 && y0 == y1) break;
            if (PenDashBit(pen.Style, step))
            {
                if (w == 1)
                {
                    PutPixelRaw(dc, x0, y0, color, useRop2: true);
                }
                else
                {
                    int r0 = -(w / 2), r1 = r0 + w;
                    for (int oy = r0; oy < r1; oy++)
                        for (int ox = r0; ox < r1; ox++)
                            PutPixelRaw(dc, x0 + ox, y0 + oy, color, useRop2: true);
                }
            }
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
            step++;
        }
    }

    public static void DrawPolylineDevice(GdiDc dc, ReadOnlySpan<GdiPoint> pts, bool closed = false)
    {
        if (pts.Length < 2) return;
        for (int i = 0; i < pts.Length - 1; i++)
        {
            bool skip = closed || i < pts.Length - 2;
            DrawLineDevice(dc, pts[i].X, pts[i].Y, pts[i + 1].X, pts[i + 1].Y, skipLast: skip);
        }
        if (closed)
            DrawLineDevice(dc, pts[^1].X, pts[^1].Y, pts[0].X, pts[0].Y, skipLast: true);
    }

    public static void FillPolygonDevice(GdiDc dc, GdiPoint[][] contours, int fillMode)
    {
        if (dc.S.Brush.IsNull || contours.Length == 0) return;
        int minY = int.MaxValue, maxY = int.MinValue;
        foreach (var c in contours)
            foreach (var p in c) { if (p.Y < minY) minY = p.Y; if (p.Y > maxY) maxY = p.Y; }
        minY = Math.Max(0, minY);
        maxY = Math.Min(dc.Surface.Height - 1, maxY);
        if (minY > maxY) return;

        var edges = new List<(int x, int dir)>();
        for (int y = minY; y <= maxY; y++)
        {
            edges.Clear();
            foreach (var c in contours)
            {
                if (c.Length < 2) continue;
                for (int i = 0; i < c.Length; i++)
                {
                    var a = c[i];
                    var b = c[(i + 1) % c.Length];
                    if (a.Y == b.Y) continue;
                    int dir = a.Y < b.Y ? 1 : -1;
                    int yMin = Math.Min(a.Y, b.Y), yMax = Math.Max(a.Y, b.Y);
                    if (y < yMin || y >= yMax) continue;
                    double ix = a.X + (double)(y - a.Y) * (b.X - a.X) / (b.Y - a.Y);
                    edges.Add(((int)Math.Round(ix), dir));
                }
            }
            if (edges.Count < 2) continue;
            edges.Sort((u, v) => u.x.CompareTo(v.x));
            if (fillMode == ALTERNATE)
            {
                for (int i = 0; i + 1 < edges.Count; i += 2)
                {
                    int xStart = Math.Max(0, edges[i].x);
                    int xEnd = Math.Min(dc.Surface.Width, edges[i + 1].x);
                    for (int x = xStart; x < xEnd; x++)
                        if (IsPointVisible(dc, x, y) && SampleBrush(dc, x, y, out uint col))
                            PutPixelRaw(dc, x, y, col, useRop2: true);
                }
            }
            else // WINDING
            {
                int w = 0;
                for (int i = 0; i + 1 < edges.Count; i++)
                {
                    w += edges[i].dir;
                    if (w != 0)
                    {
                        int xStart = Math.Max(0, edges[i].x);
                        int xEnd = Math.Min(dc.Surface.Width, edges[i + 1].x);
                        for (int x = xStart; x < xEnd; x++)
                            if (IsPointVisible(dc, x, y) && SampleBrush(dc, x, y, out uint col))
                                PutPixelRaw(dc, x, y, col, useRop2: true);
                    }
                }
            }
        }
    }

    public static GdiPoint[] BuildEllipsePoints(int l, int t, int r, int b, int segments = 0)
    {
        int x0 = Math.Min(l, r), y0 = Math.Min(t, b), x1 = Math.Max(l, r), y1 = Math.Max(t, b);
        double cx = (x0 + x1 - 1) * 0.5, cy = (y0 + y1 - 1) * 0.5;
        double rx = Math.Max(0.5, (x1 - x0 - 1) * 0.5), ry = Math.Max(0.5, (y1 - y0 - 1) * 0.5);
        int n = segments > 0 ? segments : Math.Clamp((int)Math.Ceiling((rx + ry) * 1.5), 16, 256);
        var pts = new GdiPoint[n];
        for (int i = 0; i < n; i++)
        {
            double a = i * 2.0 * Math.PI / n;
            pts[i] = new((int)Math.Round(cx + rx * Math.Cos(a)), (int)Math.Round(cy + ry * Math.Sin(a)));
        }
        return pts;
    }

    public static GdiPoint[] BuildRoundRectPoints(int l, int t, int r, int b, int rw, int rh)
    {
        int x0 = Math.Min(l, r), y0 = Math.Min(t, b), x1 = Math.Max(l, r) - 1, y1 = Math.Max(t, b) - 1;
        if (x1 < x0 || y1 < y0) return [];
        double rx = Math.Clamp(Math.Abs(rw) * 0.5, 0, (x1 - x0) * 0.5);
        double ry = Math.Clamp(Math.Abs(rh) * 0.5, 0, (y1 - y0) * 0.5);
        if (rx < 1 || ry < 1)
            return [new(x0, y0), new(x1, y0), new(x1, y1), new(x0, y1)];

        var pts = new List<GdiPoint>(36);
        void Corner(double cx, double cy, double startDeg, double endDeg)
        {
            for (int i = 0; i <= 8; i++)
            {
                double a = (startDeg + (endDeg - startDeg) * i / 8.0) * Math.PI / 180.0;
                pts.Add(new((int)Math.Round(cx + rx * Math.Cos(a)), (int)Math.Round(cy + ry * Math.Sin(a))));
            }
        }
        Corner(x1 - rx, y0 + ry, -90, 0);
        Corner(x1 - rx, y1 - ry, 0, 90);
        Corner(x0 + rx, y1 - ry, 90, 180);
        Corner(x0 + rx, y0 + ry, 180, 270);
        return [.. pts];
    }

    public static GdiPoint[] BuildArcPoints(int l, int t, int r, int b, int sx, int sy, int ex, int ey, bool ccw)
    {
        int x0 = Math.Min(l, r), y0 = Math.Min(t, b), x1 = Math.Max(l, r), y1 = Math.Max(t, b);
        double cx = (x0 + x1 - 1) * 0.5, cy = (y0 + y1 - 1) * 0.5;
        double rx = Math.Max(0.5, (x1 - x0 - 1) * 0.5), ry = Math.Max(0.5, (y1 - y0 - 1) * 0.5);
        double aStart = Math.Atan2((sy - cy) / ry, (sx - cx) / rx);
        double aEnd = Math.Atan2((ey - cy) / ry, (ex - cx) / rx);
        // In screen coordinates (+Y down), standard CCW on screen decreases angle
        double span = ccw ? (aStart - aEnd) : (aEnd - aStart);
        while (span <= 0) span += 2 * Math.PI;
        if (Math.Abs(sx - ex) == 0 && Math.Abs(sy - ey) == 0) span = 2 * Math.PI;
        int steps = Math.Clamp((int)Math.Ceiling(span * Math.Max(rx, ry) * 0.5), 8, 256);
        var pts = new GdiPoint[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            double a = ccw ? (aStart - span * i / steps) : (aStart + span * i / steps);
            pts[i] = new((int)Math.Round(cx + rx * Math.Cos(a)), (int)Math.Round(cy + ry * Math.Sin(a)));
        }
        return pts;
    }

    public static void DrawPolygonOutlineDevice(GdiDc dc, GdiPoint[] pts)
    {
        if (pts.Length < 2) return;
        DrawPolylineDevice(dc, pts, closed: true);
    }

    // ------------------------------------------------------------------ Bezier & Path helpers

    public static void FlattenBezier(GdiPoint p0, GdiPoint p1, GdiPoint p2, GdiPoint p3, List<GdiPoint> outPts, int depth = 0)
    {
        if (depth >= 5) { outPts.Add(p3); return; }
        int d1 = Math.Abs(p1.X - p0.X) + Math.Abs(p1.Y - p0.Y) + Math.Abs(p2.X - p1.X) + Math.Abs(p2.Y - p1.Y) + Math.Abs(p3.X - p2.X) + Math.Abs(p3.Y - p2.Y);
        if (d1 <= 8) { outPts.Add(p3); return; }
        double x01 = (p0.X + p1.X) * 0.5, y01 = (p0.Y + p1.Y) * 0.5;
        double x12 = (p1.X + p2.X) * 0.5, y12 = (p1.Y + p2.Y) * 0.5;
        double x23 = (p2.X + p3.X) * 0.5, y23 = (p2.Y + p3.Y) * 0.5;
        double x012 = (x01 + x12) * 0.5, y012 = (y01 + y12) * 0.5;
        double x123 = (x12 + x23) * 0.5, y123 = (y12 + y23) * 0.5;
        double x0123 = (x012 + x123) * 0.5, y0123 = (y012 + y123) * 0.5;
        var mid = new GdiPoint((int)Math.Round(x0123), (int)Math.Round(y0123));
        FlattenBezier(p0, new((int)Math.Round(x01), (int)Math.Round(y01)), new((int)Math.Round(x012), (int)Math.Round(y012)), mid, outPts, depth + 1);
        FlattenBezier(mid, new((int)Math.Round(x123), (int)Math.Round(y123)), new((int)Math.Round(x23), (int)Math.Round(y23)), p3, outPts, depth + 1);
    }

    public static List<(GdiPoint[] pts, bool closed)> ExtractPathContours(GdiDc dc)
    {
        var contours = new List<(GdiPoint[], bool)>();
        var cur = new List<GdiPoint>();
        bool closed = false;
        void Flush()
        {
            if (cur.Count > 0) contours.Add(([.. cur], closed));
            cur.Clear();
            closed = false;
        }
        for (int i = 0; i < dc.PathPoints.Count; i++)
        {
            var pt = dc.PathPoints[i];
            byte baseType = (byte)(pt.Type & ~PT_CLOSEFIGURE);
            if (baseType == PT_MOVETO)
            {
                Flush();
                cur.Add(new(pt.X, pt.Y));
            }
            else if (baseType == PT_LINETO)
            {
                cur.Add(new(pt.X, pt.Y));
            }
            else if (baseType == PT_BEZIERTO && i + 2 < dc.PathPoints.Count && cur.Count > 0)
            {
                var p0 = cur[^1];
                var p1 = new GdiPoint(pt.X, pt.Y);
                var p2 = new GdiPoint(dc.PathPoints[i + 1].X, dc.PathPoints[i + 1].Y);
                var p3 = new GdiPoint(dc.PathPoints[i + 2].X, dc.PathPoints[i + 2].Y);
                FlattenBezier(p0, p1, p2, p3, cur);
                i += 2;
                pt = dc.PathPoints[i];
            }
            if ((pt.Type & PT_CLOSEFIGURE) != 0) closed = true;
        }
        Flush();
        return contours;
    }

    public static void RecordPathPolyline(GdiDc dc, ReadOnlySpan<GdiPoint> pts, bool closed, bool moveFirst)
    {
        if (pts.Length == 0) return;
        if (moveFirst)
            dc.PathPoints.Add(new PathPoint { X = pts[0].X, Y = pts[0].Y, Type = PT_MOVETO });
        for (int i = moveFirst ? 1 : 0; i < pts.Length; i++)
        {
            byte t = PT_LINETO;
            if (closed && i == pts.Length - 1) t |= PT_CLOSEFIGURE;
            dc.PathPoints.Add(new PathPoint { X = pts[i].X, Y = pts[i].Y, Type = t });
        }
    }

    // ------------------------------------------------------------------ Region Operations

    public static GdiRegion CombineRegions(GdiRegion? s1, GdiRegion? s2, int mode)
    {
        if (mode == RGN_COPY) return s1?.Clone() ?? new GdiRegion();
        if (s1 == null && s2 == null) return new GdiRegion();
        var r1 = s1?.Rects ?? [];
        var r2 = s2?.Rects ?? [];
        if (mode == RGN_AND && (r1.Count == 0 || r2.Count == 0)) return new GdiRegion();
        if (mode == RGN_DIFF && r1.Count == 0) return new GdiRegion();

        var ys = new SortedSet<int>();
        foreach (var r in r1) { ys.Add(r.Top); ys.Add(r.Bottom); }
        foreach (var r in r2) { ys.Add(r.Top); ys.Add(r.Bottom); }
        int[] yArr = [.. ys];
        var outRects = new List<GdiRect>();

        for (int yi = 0; yi + 1 < yArr.Length; yi++)
        {
            int y0 = yArr[yi], y1 = yArr[yi + 1];
            if (y0 >= y1) continue;
            var xs = new SortedSet<int>();
            foreach (var r in r1) if (r.Top <= y0 && r.Bottom >= y1) { xs.Add(r.Left); xs.Add(r.Right); }
            foreach (var r in r2) if (r.Top <= y0 && r.Bottom >= y1) { xs.Add(r.Left); xs.Add(r.Right); }
            int[] xArr = [.. xs];
            for (int xi = 0; xi + 1 < xArr.Length; xi++)
            {
                int x0 = xArr[xi], x1 = xArr[xi + 1];
                if (x0 >= x1) continue;
                bool in1 = false, in2 = false;
                for (int k = 0; k < r1.Count; k++)
                    if (r1[k].Top <= y0 && r1[k].Bottom >= y1 && r1[k].Left <= x0 && r1[k].Right >= x1) { in1 = true; break; }
                for (int k = 0; k < r2.Count; k++)
                    if (r2[k].Top <= y0 && r2[k].Bottom >= y1 && r2[k].Left <= x0 && r2[k].Right >= x1) { in2 = true; break; }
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
                { match = i; break; }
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

    // ------------------------------------------------------------------ Blitting

    public static void StretchBlitRect(GdiDc dst, int dx, int dy, int dw, int dh,
                                       GdiDc? src, int sx, int sy, int sw, int sh, uint rop)
    {
        if (dw == 0 || dh == 0) return;
        bool flipX = dw < 0, flipY = dh < 0;
        if (dw < 0) { dx += dw; dw = -dw; }
        if (dh < 0) { dy += dh; dh = -dh; }
        if (sw < 0) { sx += sw; sw = -sw; flipX = !flipX; }
        if (sh < 0) { sy += sh; sh = -sh; flipY = !flipY; }

        bool monoToColor = src != null && src.Surface.BitsPerPixel == 1 && dst.Surface.BitsPerPixel > 1;
        bool colorToMono = src != null && src.Surface.BitsPerPixel > 1 && dst.Surface.BitsPerPixel == 1;
        uint dstText = ColorRefToBgra(dst.S.TextColor);
        uint dstBk = ColorRefToBgra(dst.S.BkColor);
        uint srcBk = src != null ? ColorRefToBgra(src.S.BkColor) : 0xFFFFFFFFu;

        // Snapshot source region when src and dst share the same bitmap to handle overlapping blits cleanly
        uint[]? srcCopy = null;
        if (src != null && ReferenceEquals(src.Surface, dst.Surface) && sw > 0 && sh > 0)
        {
            srcCopy = new uint[sw * sh];
            for (int ry = 0; ry < sh; ry++)
                for (int rx = 0; rx < sw; rx++)
                    srcCopy[ry * sw + rx] = src.Surface.GetPixelBgra(sx + rx, sy + ry);
        }

        uint ReadSrcPixel(int ix, int iy)
        {
            uint c = srcCopy != null
                ? ((uint)ix < (uint)sw && (uint)iy < (uint)sh ? srcCopy[iy * sw + ix] : 0u)
                : src!.Surface.GetPixelBgra(sx + ix, sy + iy);
            if (monoToColor)
                return (c & 0xFFFFFF) == 0 ? dstText : dstBk;
            if (colorToMono)
                return (c & 0xFFFFFF) == (srcBk & 0xFFFFFF) ? 0xFFFFFFFFu : 0xFF000000u;
            return c;
        }

        for (int py = 0; py < dh; py++)
        {
            int y = dy + py;
            if ((uint)y >= (uint)dst.Surface.Height) continue;
            int syIdx = src != null && sh > 0 ? (flipY ? (dh - 1 - py) : py) * sh / dh : 0;
            for (int px = 0; px < dw; px++)
            {
                int x = dx + px;
                if (!IsPointVisible(dst, x, y)) continue;
                uint s = 0;
                if (src != null && sw > 0 && sh > 0)
                {
                    int sxIdx = (flipX ? (dw - 1 - px) : px) * sw / dw;
                    s = ReadSrcPixel(sxIdx, syIdx);
                }
                uint p = SampleBrush(dst, x, y, out uint pb) ? pb : 0xFFFFFFFFu;
                uint d = dst.Surface.GetPixelBgra(x, y);
                dst.Surface.SetPixelBgra(x, y, ApplyRop3(rop, p, s, d));
            }
        }
    }

    // ------------------------------------------------------------------ DIB Decoding / Encoding

    public static uint[]? DecodeDibBits(GdiDc? dc, uint pbmi, uint pBits, out DibHeaderInfo info)
    {
        if (!ReadDibHeader(pbmi, out info) || pBits == 0) return null;
        var pal = ReadDibPalette(dc, pbmi, info, DIB_RGB_COLORS);
        int w = info.Width, h = info.Height;
        var pixels = new uint[w * h];

        if (info.Compression == BI_RLE8 || info.Compression == BI_RLE4)
        {
            Array.Fill(pixels, pal != null && pal.Length > 0 ? pal[0] : 0xFF000000u);
            DecodeRle(pBits, w, h, info.TopDown, info.Compression == BI_RLE4, pal, pixels);
            return pixels;
        }

        int stride = DibStrideBytes(w, info.BitCount);
        for (int y = 0; y < h; y++)
        {
            int srcRow = info.TopDown ? y : (h - 1 - y);
            uint rowPtr = pBits + (uint)(srcRow * stride);
            for (int x = 0; x < w; x++)
            {
                uint c = info.BitCount switch
                {
                    32 => info.Compression == BI_BITFIELDS
                        ? UnpackBitfields(M.Read32(rowPtr + (uint)x * 4), info.MaskR, info.MaskG, info.MaskB)
                        : (M.Read32(rowPtr + (uint)x * 4) | 0xFF000000u),
                    24 => 0xFF000000u | ((uint)M.Read8(rowPtr + (uint)x * 3 + 2) << 16)
                                      | ((uint)M.Read8(rowPtr + (uint)x * 3 + 1) << 8)
                                      | M.Read8(rowPtr + (uint)x * 3),
                    16 => UnpackBitfields(M.Read16(rowPtr + (uint)x * 2), info.MaskR, info.MaskG, info.MaskB),
                    8 => PaletteLookup(pal, M.Read8(rowPtr + (uint)x)),
                    4 => PaletteLookup(pal, (x & 1) == 0 ? (M.Read8(rowPtr + (uint)(x >> 1)) >> 4) & 0xF : M.Read8(rowPtr + (uint)(x >> 1)) & 0xF),
                    1 => PaletteLookup(pal, (M.Read8(rowPtr + (uint)(x >> 3)) >> (7 - (x & 7))) & 1),
                    _ => 0xFF000000u,
                };
                pixels[y * w + x] = c;
            }
        }
        return pixels;
    }

    static uint PaletteLookup(uint[]? pal, int idx)
    {
        if (pal != null && (uint)idx < (uint)pal.Length) return pal[idx];
        return idx == 0 ? 0xFF000000u : 0xFFFFFFFFu;
    }

    static void DecodeRle(uint pBits, int w, int h, bool topDown, bool is4, uint[]? pal, uint[] pixels)
    {
        uint p = pBits;
        int x = 0, y = 0;
        while (y < h)
        {
            byte count = M.Read8(p++), val = M.Read8(p++);
            if (count > 0)
            {
                for (int i = 0; i < count && x < w; i++)
                {
                    int idx = is4 ? ((i & 1) == 0 ? (val >> 4) & 0xF : val & 0xF) : val;
                    int dstY = topDown ? y : (h - 1 - y);
                    if ((uint)dstY < (uint)h) pixels[dstY * w + x] = PaletteLookup(pal, idx);
                    x++;
                }
            }
            else if (val == 0) { x = 0; y++; }
            else if (val == 1) break;
            else if (val == 2) { x += M.Read8(p++); y += M.Read8(p++); }
            else
            {
                int abs = val;
                for (int i = 0; i < abs; i++)
                {
                    int idx;
                    if (is4)
                    {
                        byte b = (i & 1) == 0 ? M.Read8(p) : M.Read8(p++);
                        idx = (i & 1) == 0 ? (b >> 4) & 0xF : b & 0xF;
                        if (i == abs - 1 && (i & 1) == 0) p++;
                    }
                    else idx = M.Read8(p++);
                    int dstY = topDown ? y : (h - 1 - y);
                    if (x < w && (uint)dstY < (uint)h) pixels[dstY * w + x] = PaletteLookup(pal, idx);
                    x++;
                }
                int bytesRead = is4 ? (abs + 1) / 2 : abs;
                if ((bytesRead & 1) != 0) p++;
            }
        }
    }
}
