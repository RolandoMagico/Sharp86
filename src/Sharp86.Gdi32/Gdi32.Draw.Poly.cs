using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>gdi32.dll: polygons, polylines and Bezier curves.</summary>
public static partial class Gdi32
{
    [Export]
    public static bool PolyBezier(uint hdc, uint pPts, uint cpt)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || cpt < 4 || (cpt - 1) % 3 != 0)
        {
            return false;
        }

        var p0 = ReadPoint(pPts);
        var d0 = dc.LpToDp(p0.X, p0.Y);
        if (dc.PathOpen)
        {
            dc.PathPoints.Add(new PathPoint { X = d0.X, Y = d0.Y, Type = PT_MOVETO });
            for (uint i = 1; i < cpt; i++)
            {
                var lp = ReadPoint(pPts + (i * 8));
                var dp = dc.LpToDp(lp.X, lp.Y);
                dc.PathPoints.Add(new PathPoint { X = dp.X, Y = dp.Y, Type = PT_BEZIERTO });
            }

            return true;
        }

        var flat = new List<GdiPoint> { d0 };
        for (uint i = 1; i + 2 < cpt; i += 3)
        {
            var lp1 = ReadPoint(pPts + (i * 8));
            var lp2 = ReadPoint(pPts + ((i + 1) * 8));
            var lp3 = ReadPoint(pPts + ((i + 2) * 8));
            FlattenBezier(flat[^1], dc.LpToDp(lp1.X, lp1.Y), dc.LpToDp(lp2.X, lp2.Y), dc.LpToDp(lp3.X, lp3.Y), flat);
        }

        DrawPolylineDevice(dc, flat.ToArray(), closed: false);
        return true;
    }

    [Export]
    public static bool PolyBezierTo(uint hdc, uint pPts, uint cpt)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || cpt < 3 || cpt % 3 != 0)
        {
            return false;
        }

        var d0 = dc.LpToDp(dc.S.CurX, dc.S.CurY);
        GdiPoint lastLp = new(dc.S.CurX, dc.S.CurY);
        if (dc.PathOpen)
        {
            if (dc.PathPoints.Count == 0)
            {
                dc.PathPoints.Add(new PathPoint { X = d0.X, Y = d0.Y, Type = PT_MOVETO });
            }

            for (uint i = 0; i < cpt; i++)
            {
                lastLp = ReadPoint(pPts + (i * 8));
                var dp = dc.LpToDp(lastLp.X, lastLp.Y);
                dc.PathPoints.Add(new PathPoint { X = dp.X, Y = dp.Y, Type = PT_BEZIERTO });
            }

            dc.S.CurX = lastLp.X;
            dc.S.CurY = lastLp.Y;
            return true;
        }

        var flat = new List<GdiPoint> { d0 };
        for (uint i = 0; i + 2 < cpt; i += 3)
        {
            var lp1 = ReadPoint(pPts + (i * 8));
            var lp2 = ReadPoint(pPts + ((i + 1) * 8));
            lastLp = ReadPoint(pPts + ((i + 2) * 8));
            FlattenBezier(flat[^1], dc.LpToDp(lp1.X, lp1.Y), dc.LpToDp(lp2.X, lp2.Y), dc.LpToDp(lastLp.X, lastLp.Y), flat);
        }

        DrawPolylineDevice(dc, flat.ToArray(), closed: false);
        dc.S.CurX = lastLp.X;
        dc.S.CurY = lastLp.Y;
        return true;
    }

    [Export]
    public static bool PolyDraw(uint hdc, uint pPts, uint pTypes, int cpt)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || pTypes == 0 || cpt <= 0)
        {
            return false;
        }

        var subStart = dc.LpToDp(dc.S.CurX, dc.S.CurY);
        for (int i = 0; i < cpt; i++)
        {
            var lp = ReadPoint(pPts + ((uint)i * 8));
            var dp = dc.LpToDp(lp.X, lp.Y);
            byte t = M.Read8(pTypes + (uint)i);
            byte baseT = (byte)(t & ~PT_CLOSEFIGURE);
            if (dc.PathOpen)
            {
                dc.PathPoints.Add(new PathPoint { X = dp.X, Y = dp.Y, Type = t });
            }
            else if (baseT == PT_MOVETO)
            {
                subStart = dp;
            }
            else if (baseT == PT_LINETO)
            {
                var cur = dc.LpToDp(dc.S.CurX, dc.S.CurY);
                DrawLineDevice(dc, cur.X, cur.Y, dp.X, dp.Y);
                if ((t & PT_CLOSEFIGURE) != 0)
                {
                    DrawLineDevice(dc, dp.X, dp.Y, subStart.X, subStart.Y);
                }
            }
            else if (baseT == PT_BEZIERTO && i + 2 < cpt)
            {
                var cur = dc.LpToDp(dc.S.CurX, dc.S.CurY);
                var lp2 = ReadPoint(pPts + ((uint)(i + 1) * 8));
                var lp3 = ReadPoint(pPts + ((uint)(i + 2) * 8));
                var flat = new List<GdiPoint> { cur };
                FlattenBezier(cur, dp, dc.LpToDp(lp2.X, lp2.Y), dc.LpToDp(lp3.X, lp3.Y), flat);
                DrawPolylineDevice(dc, flat.ToArray(), closed: false);
                lp = lp3;
                dp = flat[^1];
                byte tEnd = M.Read8(pTypes + (uint)(i + 2));
                if ((tEnd & PT_CLOSEFIGURE) != 0)
                {
                    DrawLineDevice(dc, dp.X, dp.Y, subStart.X, subStart.Y);
                }

                i += 2;
            }

            dc.S.CurX = lp.X;
            dc.S.CurY = lp.Y;
        }

        return true;
    }

    [Export]
    public static bool Polygon(uint hdc, uint pPts, int cpt)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || cpt < 2)
        {
            return false;
        }

        var pts = new GdiPoint[cpt];
        for (int i = 0; i < cpt; i++)
        {
            var lp = ReadPoint(pPts + ((uint)i * 8));
            pts[i] = dc.LpToDp(lp.X, lp.Y);
        }

        if (dc.PathOpen)
        {
            RecordPathPolyline(dc, pts, closed: true, moveFirst: true);
            return true;
        }

        FillPolygonDevice(dc, [pts], dc.S.PolyFillMode);
        DrawPolygonOutlineDevice(dc, pts);
        return true;
    }

    [Export]
    public static bool Polyline(uint hdc, uint pPts, int cpt)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || cpt < 2)
        {
            return false;
        }

        var pts = new GdiPoint[cpt];
        for (int i = 0; i < cpt; i++)
        {
            var lp = ReadPoint(pPts + ((uint)i * 8));
            pts[i] = dc.LpToDp(lp.X, lp.Y);
        }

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
    public static bool PolylineTo(uint hdc, uint pPts, uint cpt)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || cpt == 0)
        {
            return false;
        }

        var start = dc.LpToDp(dc.S.CurX, dc.S.CurY);
        var pts = new GdiPoint[cpt + 1];
        pts[0] = start;
        GdiPoint lastLp = new(dc.S.CurX, dc.S.CurY);
        for (int i = 0; i < (int)cpt; i++)
        {
            lastLp = ReadPoint(pPts + ((uint)i * 8));
            pts[i + 1] = dc.LpToDp(lastLp.X, lastLp.Y);
        }

        if (dc.PathOpen)
        {
            RecordPathPolyline(dc, pts.AsSpan(1), closed: false, moveFirst: dc.PathPoints.Count == 0);
        }
        else
        {
            DrawPolylineDevice(dc, pts, closed: false);
        }

        dc.S.CurX = lastLp.X;
        dc.S.CurY = lastLp.Y;
        return true;
    }

    [Export]
    public static bool PolyPolygon(uint hdc, uint pPts, uint pCounts, int cPolys)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || pCounts == 0 || cPolys <= 0)
        {
            return false;
        }

        var contours = new GdiPoint[cPolys][];
        uint off = 0;
        for (int p = 0; p < cPolys; p++)
        {
            int n = Math.Max(0, (int)M.Read32(pCounts + ((uint)p * 4)));
            var arr = new GdiPoint[n];
            for (int i = 0; i < n; i++)
            {
                var lp = ReadPoint(pPts + ((off + (uint)i) * 8));
                arr[i] = dc.LpToDp(lp.X, lp.Y);
            }

            contours[p] = arr;
            off += (uint)n;
        }

        if (dc.PathOpen)
        {
            foreach (var c in contours)
            {
                RecordPathPolyline(dc, c, closed: true, moveFirst: true);
            }

            return true;
        }

        FillPolygonDevice(dc, contours, dc.S.PolyFillMode);
        foreach (var c in contours)
        {
            DrawPolygonOutlineDevice(dc, c);
        }

        return true;
    }

    [Export]
    public static bool PolyPolyline(uint hdc, uint pPts, uint pCounts, uint cPolys)
    {
        var dc = GetDc(hdc);
        if (dc == null || pPts == 0 || pCounts == 0)
        {
            return false;
        }

        uint off = 0;
        for (uint p = 0; p < cPolys; p++)
        {
            int n = (int)M.Read32(pCounts + (p * 4));
            if (n >= 2)
            {
                Polyline(hdc, pPts + (off * 8), n);
            }

            off += (uint)Math.Max(0, n);
        }

        return true;
    }
}
