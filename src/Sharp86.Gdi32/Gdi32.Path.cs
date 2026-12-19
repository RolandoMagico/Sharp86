using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>gdi32.dll: paths and Bezier curves.</content>
public static partial class Gdi32
{
    public static void FlattenBezier(GdiPoint p0, GdiPoint p1, GdiPoint p2, GdiPoint p3, List<GdiPoint> outPts, int depth = 0)
    {
        if (depth >= 5)
        {
            outPts.Add(p3);
            return;
        }

        int d1 = Math.Abs(p1.X - p0.X) + Math.Abs(p1.Y - p0.Y) + Math.Abs(p2.X - p1.X) + Math.Abs(p2.Y - p1.Y) + Math.Abs(p3.X - p2.X) + Math.Abs(p3.Y - p2.Y);
        if (d1 <= 8)
        {
            outPts.Add(p3);
            return;
        }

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
            if (cur.Count > 0)
            {
                contours.Add(([.. cur], closed));
            }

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

            if ((pt.Type & PT_CLOSEFIGURE) != 0)
            {
                closed = true;
            }
        }

        Flush();
        return contours;
    }

    public static void RecordPathPolyline(GdiDc dc, ReadOnlySpan<GdiPoint> pts, bool closed, bool moveFirst)
    {
        if (pts.Length == 0)
        {
            return;
        }

        if (moveFirst)
        {
            dc.PathPoints.Add(new PathPoint { X = pts[0].X, Y = pts[0].Y, Type = PT_MOVETO });
        }

        for (int i = moveFirst ? 1 : 0; i < pts.Length; i++)
        {
            byte t = PT_LINETO;
            if (closed && i == pts.Length - 1)
            {
                t |= PT_CLOSEFIGURE;
            }

            dc.PathPoints.Add(new PathPoint { X = pts[i].X, Y = pts[i].Y, Type = t });
        }
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static bool AbortPath(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        dc.PathOpen = false;
        dc.PathReady = false;
        dc.PathPoints.Clear();
        return true;
    }

    [Export]
    public static bool BeginPath(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        dc.PathPoints.Clear();
        dc.PathOpen = true;
        dc.PathReady = false;
        return true;
    }

    [Export]
    public static bool CloseFigure(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.PathOpen || dc.PathPoints.Count == 0)
        {
            return false;
        }

        var last = dc.PathPoints[^1];
        last.Type |= PT_CLOSEFIGURE;
        dc.PathPoints[^1] = last;
        return true;
    }

    [Export]
    public static bool EndPath(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.PathOpen)
        {
            return false;
        }

        dc.PathOpen = false;
        dc.PathReady = true;
        return true;
    }

    [Export]
    public static bool FillPath(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.PathReady)
        {
            return false;
        }

        var contours = ExtractPathContours(dc).Select(c => c.pts).ToArray();
        FillPolygonDevice(dc, contours, dc.S.PolyFillMode);
        dc.PathReady = false;
        dc.PathPoints.Clear();
        return true;
    }

    [Export]
    public static bool FlattenPath(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.PathReady)
        {
            return false;
        }

        var contours = ExtractPathContours(dc);
        dc.PathPoints.Clear();
        foreach (var (pts, closed) in contours) RecordPathPolyline(dc, pts, closed, moveFirst: true);
        return true;
    }

    [Export]
    public static bool GetMiterLimit(uint hdc, uint pLimit)
    {
        var dc = GetDc(hdc);
        if (dc == null || pLimit == 0)
        {
            return false;
        }

        M.Write32(pLimit, BitConverter.SingleToUInt32Bits(dc.S.MiterLimit));
        return true;
    }

    [Export]
    public static int GetPath(uint hdc, uint pPts, uint pTypes, int cpt)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.PathReady)
        {
            return -1;
        }

        int n = dc.PathPoints.Count;
        if (cpt == 0)
        {
            return n;
        }

        if (cpt < n || pPts == 0 || pTypes == 0)
        {
            return -1;
        }

        for (int i = 0; i < n; i++)
        {
            var pt = dc.PathPoints[i];
            var lp = dc.DpToLp(pt.X, pt.Y);
            WritePoint(pPts + ((uint)i * 8), lp.X, lp.Y);
            M.Write8(pTypes + (uint)i, pt.Type);
        }

        return n;
    }

    [Export]
    public static bool SelectClipPath(uint hdc, int mode)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.PathReady)
        {
            return false;
        }

        var contours = ExtractPathContours(dc).Select(c => c.pts).ToArray();
        uint hrgn = RasterizeContours(contours, dc.S.PolyFillMode);
        int res = ExtSelectClipRgn(hdc, hrgn, mode);
        DeleteObject(hrgn);
        dc.PathReady = false;
        dc.PathPoints.Clear();
        return res != RGN_ERROR;
    }

    [Export]
    public static bool SetMiterLimit(uint hdc, float limit, uint pOldLimit)
    {
        var dc = GetDc(hdc);
        if (dc == null)
        {
            return false;
        }

        if (pOldLimit != 0)
        {
            M.Write32(pOldLimit, BitConverter.SingleToUInt32Bits(dc.S.MiterLimit));
        }

        dc.S.MiterLimit = limit;
        return true;
    }

    [Export]
    public static bool StrokeAndFillPath(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.PathReady)
        {
            return false;
        }

        var extracted = ExtractPathContours(dc);
        FillPolygonDevice(dc, extracted.Select(c => c.pts).ToArray(), dc.S.PolyFillMode);
        foreach (var (pts, closed) in extracted) DrawPolylineDevice(dc, pts, closed);
        dc.PathReady = false;
        dc.PathPoints.Clear();
        return true;
    }

    [Export]
    public static bool StrokePath(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.PathReady)
        {
            return false;
        }

        foreach (var (pts, closed) in ExtractPathContours(dc))
            DrawPolylineDevice(dc, pts, closed);
        dc.PathReady = false;
        dc.PathPoints.Clear();
        return true;
    }

    [Export]
    public static bool WidenPath(uint hdc)
    {
        var dc = GetDc(hdc);
        return dc != null && dc.PathReady && FlattenPath(hdc);
    }
}
