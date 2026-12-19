using Sharp86.Runtime;

namespace Sharp86.Dlls;

/// <summary>gdi32.dll: lines, curves and shapes.</summary>
public static partial class Gdi32
{
    public const uint FLOODFILLBORDER = 0;
    public const uint FLOODFILLSURFACE = 1;

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static bool AngleArc(uint hdc, int x, int y, uint r, float startAngle, float sweepAngle)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        var c = dc.LpToDp(x, y);
        int steps = Math.Clamp((int)Math.Ceiling(Math.Abs(sweepAngle) / 5.0), 4, 256);
        var pts = new GdiPoint[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            double a = (startAngle + (sweepAngle * i / steps)) * Math.PI / 180.0;
            pts[i] = new((int)Math.Round(c.X + (r * Math.Cos(a))), (int)Math.Round(c.Y - (r * Math.Sin(a))));
        }

        var cur = dc.LpToDp(dc.S.CurX, dc.S.CurY);
        if (dc.PathOpen)
        {
            if (dc.PathPoints.Count == 0)
            {
                dc.PathPoints.Add(new PathPoint { X = cur.X, Y = cur.Y, Type = PT_MOVETO });
            }

            RecordPathPolyline(dc, pts, closed: false, moveFirst: false);
        }
        else
        {
            DrawLineDevice(dc, cur.X, cur.Y, pts[0].X, pts[0].Y);
            DrawPolylineDevice(dc, pts, closed: false);
        }

        var endLp = dc.DpToLp(pts[^1].X, pts[^1].Y);
        dc.S.CurX = endLp.X;
        dc.S.CurY = endLp.Y;
        return true;
    }

    [Export]
    public static bool Arc(uint hdc, int x1, int y1, int x2, int y2, int x3, int y3, int x4, int y4)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        var p0 = dc.LpToDp(x1, y1);
        var p1 = dc.LpToDp(x2, y2);
        var ps = dc.LpToDp(x3, y3);
        var pe = dc.LpToDp(x4, y4);
        var pts = BuildArcPoints(p0.X, p0.Y, p1.X, p1.Y, ps.X, ps.Y, pe.X, pe.Y, dc.S.ArcDirection == AD_COUNTERCLOCKWISE);
        if (dc.PathOpen)
        {
            RecordPathPolyline(dc, pts, closed: false, moveFirst: true);
        }
        else
        {
            DrawPolylineDevice(dc, pts, closed: false);
        }

        return true;
    }

    [Export]
    public static bool ArcTo(uint hdc, int left, int top, int right, int bottom, int xr1, int yr1, int xr2, int yr2)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        var p0 = dc.LpToDp(left, top);
        var p1 = dc.LpToDp(right, bottom);
        var ps = dc.LpToDp(xr1, yr1);
        var pe = dc.LpToDp(xr2, yr2);
        var pts = BuildArcPoints(p0.X, p0.Y, p1.X, p1.Y, ps.X, ps.Y, pe.X, pe.Y, dc.S.ArcDirection == AD_COUNTERCLOCKWISE);
        if (pts.Length > 0)
        {
            var cur = dc.LpToDp(dc.S.CurX, dc.S.CurY);
            if (dc.PathOpen)
            {
                if (dc.PathPoints.Count == 0)
                {
                    dc.PathPoints.Add(new PathPoint { X = cur.X, Y = cur.Y, Type = PT_MOVETO });
                }

                RecordPathPolyline(dc, pts, closed: false, moveFirst: false);
            }
            else
            {
                DrawLineDevice(dc, cur.X, cur.Y, pts[0].X, pts[0].Y);
                DrawPolylineDevice(dc, pts, closed: false);
            }

            var endLp = dc.DpToLp(pts[^1].X, pts[^1].Y);
            dc.S.CurX = endLp.X;
            dc.S.CurY = endLp.Y;
        }

        return true;
    }

    [Export]
    public static bool Chord(uint hdc, int x1, int y1, int x2, int y2, int x3, int y3, int x4, int y4)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        var p0 = dc.LpToDp(x1, y1);
        var p1 = dc.LpToDp(x2, y2);
        var ps = dc.LpToDp(x3, y3);
        var pe = dc.LpToDp(x4, y4);
        var pts = BuildArcPoints(p0.X, p0.Y, p1.X, p1.Y, ps.X, ps.Y, pe.X, pe.Y, dc.S.ArcDirection == AD_COUNTERCLOCKWISE);
        if (dc.PathOpen)
        {
            RecordPathPolyline(dc, pts, closed: true, moveFirst: true);
            return true;
        }

        FillPolygonDevice(dc, [pts], WINDING);
        DrawPolygonOutlineDevice(dc, pts);
        return true;
    }

    [Export]
    public static bool Ellipse(uint hdc, int left, int top, int right, int bottom)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        var p0 = dc.LpToDp(left, top);
        var p1 = dc.LpToDp(right, bottom);
        var pts = BuildEllipsePoints(p0.X, p0.Y, p1.X, p1.Y);
        if (dc.PathOpen)
        {
            RecordPathPolyline(dc, pts, closed: true, moveFirst: true);
            return true;
        }

        FillPolygonDevice(dc, [pts], WINDING);
        DrawPolygonOutlineDevice(dc, pts);
        return true;
    }

    [Export]
    public static bool ExtFloodFill(uint hdc, int x, int y, uint color, uint type)
    {
        var dc = GetDc(hdc);
        if (dc == null || dc.S.Brush.IsNull)
        {
            return false;
        }

        var dp = dc.LpToDp(x, y);
        if (!IsPointVisible(dc, dp.X, dp.Y))
        {
            return false;
        }

        uint target = ColorRefToBgra(color) & 0x00FFFFFFu;
        uint seed = dc.Surface.GetPixelBgra(dp.X, dp.Y) & 0x00FFFFFFu;
        if (type == FLOODFILLBORDER && seed == target)
        {
            return false;
        }

        if (type == FLOODFILLSURFACE && seed != target)
        {
            return false;
        }

        int w = dc.Surface.Width, h = dc.Surface.Height;
        var visited = new bool[w * h];
        var q = new Queue<(int x, int y)>();
        q.Enqueue((dp.X, dp.Y));
        visited[(dp.Y * w) + dp.X] = true;

        while (q.Count > 0)
        {
            var (cx, cy) = q.Dequeue();
            if (SampleBrush(dc, cx, cy, out uint col))
            {
                PutPixelRaw(dc, cx, cy, col, useRop2: true);
            }

            Span<(int nx, int ny)> neighbors = [(cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)];
            foreach (var (nx, ny) in neighbors)
            {
                if ((uint)nx >= (uint)w || (uint)ny >= (uint)h)
                {
                    continue;
                }

                int idx = (ny * w) + nx;
                if (visited[idx] || !IsPointVisible(dc, nx, ny))
                {
                    continue;
                }

                uint px = dc.Surface.GetPixelBgra(nx, ny) & 0x00FFFFFFu;
                bool match = type == FLOODFILLBORDER ? px != target : px == target;
                if (match)
                {
                    visited[idx] = true;
                    q.Enqueue((nx, ny));
                }
            }
        }

        return true;
    }

    [Export]
    public static bool FloodFill(uint hdc, int x, int y, uint color) =>
        ExtFloodFill(hdc, x, y, color, FLOODFILLBORDER);

    [Export]
    public static int GetArcDirection(uint hdc) => GetDc(hdc)?.S.ArcDirection ?? 0;

    [Export]
    public static bool GetCurrentPositionEx(uint hdc, uint ppt)
    {
        var dc = GetDc(hdc);
        if (dc == null || ppt == 0)
        {
            return false;
        }

        WritePoint(ppt, dc.S.CurX, dc.S.CurY);
        return true;
    }

    [Export]
    public static uint GetPixel(uint hdc, int x, int y)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return CLR_INVALID;
        }

        var dp = dc.LpToDp(x, y);
        if ((uint)dp.X >= (uint)dc.Surface.Width || (uint)dp.Y >= (uint)dc.Surface.Height)
        {
            return CLR_INVALID;
        }

        return BgraToColorRef(dc.Surface.GetPixelBgra(dp.X, dp.Y));
    }

    [Export]
    public static bool LineTo(uint hdc, int x, int y)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        var p0 = dc.LpToDp(dc.S.CurX, dc.S.CurY);
        var p1 = dc.LpToDp(x, y);
        if (dc.PathOpen)
        {
            if (dc.PathPoints.Count == 0)
            {
                dc.PathPoints.Add(new PathPoint { X = p0.X, Y = p0.Y, Type = PT_MOVETO });
            }

            dc.PathPoints.Add(new PathPoint { X = p1.X, Y = p1.Y, Type = PT_LINETO });
        }
        else
        {
            DrawLineDevice(dc, p0.X, p0.Y, p1.X, p1.Y, skipLast: true);
        }

        dc.S.CurX = x;
        dc.S.CurY = y;
        return true;
    }

    [Export]
    public static bool MoveToEx(uint hdc, int x, int y, uint ppt)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        if (ppt != 0)
        {
            WritePoint(ppt, dc.S.CurX, dc.S.CurY);
        }

        dc.S.CurX = x;
        dc.S.CurY = y;
        if (dc.PathOpen)
        {
            var dp = dc.LpToDp(x, y);
            dc.PathPoints.Add(new PathPoint { X = dp.X, Y = dp.Y, Type = PT_MOVETO });
        }

        return true;
    }

    [Export]
    public static bool Pie(uint hdc, int left, int top, int right, int bottom, int xr1, int yr1, int xr2, int yr2)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        var p0 = dc.LpToDp(left, top);
        var p1 = dc.LpToDp(right, bottom);
        var ps = dc.LpToDp(xr1, yr1);
        var pe = dc.LpToDp(xr2, yr2);
        var arc = BuildArcPoints(p0.X, p0.Y, p1.X, p1.Y, ps.X, ps.Y, pe.X, pe.Y, dc.S.ArcDirection == AD_COUNTERCLOCKWISE);
        var center = new GdiPoint((p0.X + p1.X) / 2, (p0.Y + p1.Y) / 2);
        GdiPoint[] pts = [center, .. arc];
        if (dc.PathOpen)
        {
            RecordPathPolyline(dc, pts, closed: true, moveFirst: true);
            return true;
        }

        FillPolygonDevice(dc, [pts], WINDING);
        DrawPolygonOutlineDevice(dc, pts);
        return true;
    }

    [Export]
    public static bool Rectangle(uint hdc, int left, int top, int right, int bottom)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        var p0 = dc.LpToDp(left, top);
        var p1 = dc.LpToDp(right, bottom);
        var r = new GdiRect(p0.X, p0.Y, p1.X, p1.Y).Normalized();
        if (r.IsEmpty)
        {
            return true;
        }

        GdiPoint[] pts = [new(r.Left, r.Top), new(r.Right - 1, r.Top), new(r.Right - 1, r.Bottom - 1), new(r.Left, r.Bottom - 1)];
        if (dc.PathOpen)
        {
            RecordPathPolyline(dc, pts, closed: true, moveFirst: true);
            return true;
        }

        FillRectDevice(dc, r);
        DrawPolygonOutlineDevice(dc, pts);
        return true;
    }

    [Export]
    public static bool RoundRect(uint hdc, int left, int top, int right, int bottom, int width, int height)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        var p0 = dc.LpToDp(left, top);
        var p1 = dc.LpToDp(right, bottom);
        var pts = BuildRoundRectPoints(p0.X, p0.Y, p1.X, p1.Y, width, height);
        if (pts.Length < 3)
        {
            return true;
        }

        if (dc.PathOpen)
        {
            RecordPathPolyline(dc, pts, closed: true, moveFirst: true);
            return true;
        }

        FillPolygonDevice(dc, [pts], WINDING);
        DrawPolygonOutlineDevice(dc, pts);
        return true;
    }

    [Export]
    public static int SetArcDirection(uint hdc, int dir)
    {
        var dc = GetDc(hdc);
        if (dc == null || dir is not (AD_COUNTERCLOCKWISE or AD_CLOCKWISE))
        {
            return 0;
        }

        int prev = dc.S.ArcDirection;
        dc.S.ArcDirection = dir;
        return prev;
    }

    [Export]
    public static uint SetPixel(uint hdc, int x, int y, uint color)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return CLR_INVALID;
        }

        var dp = dc.LpToDp(x, y);
        if (!IsPointVisible(dc, dp.X, dp.Y))
        {
            return CLR_INVALID;
        }

        uint bgra = ColorRefToBgra(color);
        dc.Surface.SetPixelBgra(dp.X, dp.Y, bgra);
        return BgraToColorRef(dc.Surface.GetPixelBgra(dp.X, dp.Y));
    }

    [Export]
    public static bool SetPixelV(uint hdc, int x, int y, uint color) => SetPixel(hdc, x, y, color) != CLR_INVALID;
}
