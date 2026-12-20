namespace Sharp86.Dlls;

/// <content>gdi32.dll: rasterization of lines and shapes.</content>
public static partial class Gdi32
{
    public static void PutPixelRaw(GdiDc dc, int x, int y, uint bgra, bool useRop2)
    {
        if (!IsPointVisible(dc, x, y))
        {
            return;
        }

        if (useRop2 && dc.S.Rop2 != R2_COPYPEN)
        {
            bgra = ApplyRop2(dc.S.Rop2, bgra, dc.Surface.GetPixelBgra(x, y));
        }

        dc.Surface.SetPixelBgra(x, y, bgra);
    }

    public static void FillRectDevice(GdiDc dc, GdiRect r)
    {
        if (dc.S.Brush.IsNull)
        {
            return;
        }

        r = r.Normalized().Intersect(new(0, 0, dc.Surface.Width, dc.Surface.Height));
        if (r.IsEmpty)
        {
            return;
        }

        for (int y = r.Top; y < r.Bottom; y++)
        {
            for (int x = r.Left; x < r.Right; x++)
            {
                if (IsPointVisible(dc, x, y) && SampleBrush(dc, x, y, out uint c))
                {
                    PutPixelRaw(dc, x, y, c, useRop2: true);
                }
            }
        }
    }

    // ------------------------------------------------------------------ Line & Shape Rasterization

    public static void DrawLineDevice(GdiDc dc, int x0, int y0, int x1, int y1, bool skipLast = false)
    {
        var pen = dc.S.Pen;
        if (pen.IsNull)
        {
            return;
        }

        uint color = ColorRefToBgra(dc.ResolvePenColor());
        int w = Math.Max(1, pen.Width);
        int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
        int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        int step = 0;

        while (true)
        {
            if (skipLast && x0 == x1 && y0 == y1)
            {
                break;
            }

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
                    {
                        for (int ox = r0; ox < r1; ox++)
                        {
                            PutPixelRaw(dc, x0 + ox, y0 + oy, color, useRop2: true);
                        }
                    }
                }
            }

            if (x0 == x1 && y0 == y1)
            {
                break;
            }

            int e2 = 2 * err;
            if (e2 >= dy)
            {
                err += dy;
                x0 += sx;
            }

            if (e2 <= dx)
            {
                err += dx;
                y0 += sy;
            }

            step++;
        }
    }

    public static void DrawPolylineDevice(GdiDc dc, ReadOnlySpan<GdiPoint> pts, bool closed = false)
    {
        if (pts.Length < 2)
        {
            return;
        }

        for (int i = 0; i < pts.Length - 1; i++)
        {
            bool skip = closed || i < pts.Length - 2;
            DrawLineDevice(dc, pts[i].X, pts[i].Y, pts[i + 1].X, pts[i + 1].Y, skipLast: skip);
        }

        if (closed)
        {
            DrawLineDevice(dc, pts[^1].X, pts[^1].Y, pts[0].X, pts[0].Y, skipLast: true);
        }
    }

    public static void FillPolygonDevice(GdiDc dc, GdiPoint[][] contours, int fillMode)
    {
        if (dc.S.Brush.IsNull || contours.Length == 0)
        {
            return;
        }

        int minY = int.MaxValue, maxY = int.MinValue;
        foreach (var c in contours)
        {
            foreach (var p in c)
            {
                if (p.Y < minY)
                {
                    minY = p.Y;
                }

                if (p.Y > maxY)
                {
                    maxY = p.Y;
                }
            }
        }

        minY = Math.Max(0, minY);
        maxY = Math.Min(dc.Surface.Height - 1, maxY);
        if (minY > maxY)
        {
            return;
        }

        var edges = new List<(int X, int Dir)>();
        for (int y = minY; y <= maxY; y++)
        {
            edges.Clear();
            foreach (var c in contours)
            {
                if (c.Length < 2)
                {
                    continue;
                }

                for (int i = 0; i < c.Length; i++)
                {
                    var a = c[i];
                    var b = c[(i + 1) % c.Length];
                    if (a.Y == b.Y)
                    {
                        continue;
                    }

                    int dir = a.Y < b.Y ? 1 : -1;
                    int yMin = Math.Min(a.Y, b.Y), yMax = Math.Max(a.Y, b.Y);
                    if (y < yMin || y >= yMax)
                    {
                        continue;
                    }

                    double ix = a.X + ((double)(y - a.Y) * (b.X - a.X) / (b.Y - a.Y));
                    edges.Add(((int)Math.Round(ix), dir));
                }
            }

            if (edges.Count < 2)
            {
                continue;
            }

            edges.Sort((u, v) => u.X.CompareTo(v.X));
            if (fillMode == ALTERNATE)
            {
                for (int i = 0; i + 1 < edges.Count; i += 2)
                {
                    int xStart = Math.Max(0, edges[i].X);
                    int xEnd = Math.Min(dc.Surface.Width, edges[i + 1].X);
                    for (int x = xStart; x < xEnd; x++)
                    {
                        if (IsPointVisible(dc, x, y) && SampleBrush(dc, x, y, out uint col))
                        {
                            PutPixelRaw(dc, x, y, col, useRop2: true);
                        }
                    }
                }
            }
            else
            {
                // WINDING
                int w = 0;
                for (int i = 0; i + 1 < edges.Count; i++)
                {
                    w += edges[i].Dir;
                    if (w != 0)
                    {
                        int xStart = Math.Max(0, edges[i].X);
                        int xEnd = Math.Min(dc.Surface.Width, edges[i + 1].X);
                        for (int x = xStart; x < xEnd; x++)
                        {
                            if (IsPointVisible(dc, x, y) && SampleBrush(dc, x, y, out uint col))
                            {
                                PutPixelRaw(dc, x, y, col, useRop2: true);
                            }
                        }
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
            pts[i] = new((int)Math.Round(cx + (rx * Math.Cos(a))), (int)Math.Round(cy + (ry * Math.Sin(a))));
        }

        return pts;
    }

    public static GdiPoint[] BuildRoundRectPoints(int l, int t, int r, int b, int rw, int rh)
    {
        int x0 = Math.Min(l, r), y0 = Math.Min(t, b), x1 = Math.Max(l, r) - 1, y1 = Math.Max(t, b) - 1;
        if (x1 < x0 || y1 < y0)
        {
            return [];
        }

        double rx = Math.Clamp(Math.Abs(rw) * 0.5, 0, (x1 - x0) * 0.5);
        double ry = Math.Clamp(Math.Abs(rh) * 0.5, 0, (y1 - y0) * 0.5);
        if (rx < 1 || ry < 1)
        {
            return [new(x0, y0), new(x1, y0), new(x1, y1), new(x0, y1)];
        }

        var pts = new List<GdiPoint>(36);
        void Corner(double cx, double cy, double startDeg, double endDeg)
        {
            for (int i = 0; i <= 8; i++)
            {
                double a = (startDeg + ((endDeg - startDeg) * i / 8.0)) * Math.PI / 180.0;
                pts.Add(new((int)Math.Round(cx + (rx * Math.Cos(a))), (int)Math.Round(cy + (ry * Math.Sin(a)))));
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
        while (span <= 0)
        {
            span += 2 * Math.PI;
        }

        if (Math.Abs(sx - ex) == 0 && Math.Abs(sy - ey) == 0)
        {
            span = 2 * Math.PI;
        }

        int steps = Math.Clamp((int)Math.Ceiling(span * Math.Max(rx, ry) * 0.5), 8, 256);
        var pts = new GdiPoint[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            double a = ccw ? (aStart - (span * i / steps)) : (aStart + (span * i / steps));
            pts[i] = new((int)Math.Round(cx + (rx * Math.Cos(a))), (int)Math.Round(cy + (ry * Math.Sin(a))));
        }

        return pts;
    }

    public static void DrawPolygonOutlineDevice(GdiDc dc, GdiPoint[] pts)
    {
        if (pts.Length < 2)
        {
            return;
        }

        DrawPolylineDevice(dc, pts, closed: true);
    }

    // ------------------------------------------------------------------ private helpers

    private static bool PenDashBit(uint style, int step) => (style & PS_STYLE_MASK) switch
    {
        PS_DASH => (step % 12) < 8,
        PS_DOT => (step % 4) < 2,
        PS_DASHDOT => (step % 16) switch { < 8 => true, < 10 => false, < 12 => true, _ => false },
        PS_DASHDOTDOT => (step % 20) switch { < 8 => true, < 10 => false, < 12 => true, < 14 => false, < 16 => true, _ => false },
        PS_ALTERNATE => (step & 1) == 0,
        _ => true,
    };
}
