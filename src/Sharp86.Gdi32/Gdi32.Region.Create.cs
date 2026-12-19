using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>gdi32.dll: creating regions.</summary>
public static partial class Gdi32
{
    public static GdiRegion RasterizeScanlineRegion(int y0, int y1, Func<int, IEnumerable<(int x0, int x1)>> spansForRow)
    {
        var list = new List<GdiRect>();
        for (int y = y0; y < y1; y++)
        {
            foreach (var (sx0, sx1) in spansForRow(y))
                if (sx0 < sx1)
                {
                    list.Add(new(sx0, y, sx1, y + 1));
                }
        }

        return MergeVerticalBands(list);
    }

    public static uint RasterizeContours(GdiPoint[][] contours, int fillMode)
    {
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
            {
                for (int i = 0; i < c.Length; i++)
                {
                    var a = c[i];
                    var b = c[(i + 1) % c.Length];
                    if (a.Y == b.Y)
                    {
                        continue;
                    }

                    int yMin = Math.Min(a.Y, b.Y), yMax = Math.Max(a.Y, b.Y);
                    if (y < yMin || y >= yMax)
                    {
                        continue;
                    }

                    int ix = (int)Math.Round(a.X + ((double)(y - a.Y) * (b.X - a.X) / (b.Y - a.Y)));
                    edges.Add((ix, a.Y < b.Y ? 1 : -1));
                }
            }

            edges.Sort((u, v) => u.x.CompareTo(v.x));
            var spans = new List<(int, int)>();
            if (fillMode == ALTERNATE)
            {
                for (int i = 0; i + 1 < edges.Count; i += 2)
                {
                    if (edges[i].x < edges[i + 1].x)
                    {
                        spans.Add((edges[i].x, edges[i + 1].x));
                    }
                }
            }
            else
            {
                int w = 0;
                for (int i = 0; i + 1 < edges.Count; i++)
                {
                    w += edges[i].dir;
                    if (w != 0 && edges[i].x < edges[i + 1].x)
                    {
                        spans.Add((edges[i].x, edges[i + 1].x));
                    }
                }
            }

            return spans;
        });
        rgn.Handle = E.Handles.Add(rgn);
        return rgn.Handle;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint CreateEllipticRgn(int x1, int y1, int x2, int y2)
    {
        var r = new GdiRect(x1, y1, x2, y2).Normalized();
        GdiRegion rgn;
        if (r.IsEmpty)
        {
            rgn = new GdiRegion();
        }
        else
        {
            double cx = (r.Left + r.Right) * 0.5, cy = (r.Top + r.Bottom) * 0.5;
            double rx = r.Width * 0.5, ry = r.Height * 0.5;
            rgn = RasterizeScanlineRegion(r.Top, r.Bottom, y =>
            {
                double dy = (y + 0.5 - cy) / ry;
                if (dy * dy >= 1.0)
                {
                    return [];
                }

                double dx = rx * Math.Sqrt(1.0 - (dy * dy));
                return [((int)Math.Ceiling(cx - dx), (int)Math.Floor(cx + dx + 0.5))];
            });
        }

        rgn.Handle = E.Handles.Add(rgn);
        return rgn.Handle;
    }

    [Export]
    public static uint CreateEllipticRgnIndirect(uint pRect)
    {
        if (pRect == 0)
        {
            return 0;
        }

        var r = ReadRect(pRect);
        return CreateEllipticRgn(r.Left, r.Top, r.Right, r.Bottom);
    }

    [Export]
    public static uint CreatePolygonRgn(uint pPts, int cPoints, int fillMode)
    {
        if (pPts == 0 || cPoints < 3)
        {
            return 0;
        }

        var poly = new GdiPoint[cPoints];
        for (int i = 0; i < cPoints; i++)
        {
            poly[i] = ReadPoint(pPts + ((uint)i * 8));
        }

        return RasterizeContours([poly], fillMode);
    }

    [Export]
    public static uint CreatePolyPolygonRgn(uint pPts, uint pCounts, int cPolys, int fillMode)
    {
        if (pPts == 0 || pCounts == 0 || cPolys <= 0)
        {
            return 0;
        }

        var contours = new GdiPoint[cPolys][];
        uint off = 0;
        for (int p = 0; p < cPolys; p++)
        {
            int n = Math.Max(0, (int)M.Read32(pCounts + ((uint)p * 4)));
            contours[p] = new GdiPoint[n];
            for (int i = 0; i < n; i++)
            {
                contours[p][i] = ReadPoint(pPts + ((off + (uint)i) * 8));
            }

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
        if (pRect == 0)
        {
            return 0;
        }

        var r = ReadRect(pRect);
        return CreateRectRgn(r.Left, r.Top, r.Right, r.Bottom);
    }

    [Export]
    public static uint CreateRoundRectRgn(int x1, int y1, int x2, int y2, int w, int h)
    {
        var r = new GdiRect(x1, y1, x2, y2).Normalized();
        GdiRegion rgn;
        if (r.IsEmpty)
        {
            rgn = new GdiRegion();
        }
        else
        {
            double rx = Math.Clamp(Math.Abs(w) * 0.5, 0, r.Width * 0.5);
            double ry = Math.Clamp(Math.Abs(h) * 0.5, 0, r.Height * 0.5);
            if (rx < 1 || ry < 1)
            {
                rgn = new GdiRegion([r]);
            }
            else
            {
                rgn = RasterizeScanlineRegion(r.Top, r.Bottom, y =>
                {
                    double py = y + 0.5;
                    double inset = 0;
                    if (py < r.Top + ry)
                    {
                        double dy = (r.Top + ry - py) / ry;
                        inset = rx * (1.0 - Math.Sqrt(Math.Max(0, 1.0 - (dy * dy))));
                    }
                    else if (py > r.Bottom - ry)
                    {
                        double dy = (py - (r.Bottom - ry)) / ry;
                        inset = rx * (1.0 - Math.Sqrt(Math.Max(0, 1.0 - (dy * dy))));
                    }

                    return [((int)Math.Round(r.Left + inset), (int)Math.Round(r.Right - inset))];
                });
            }
        }

        rgn.Handle = E.Handles.Add(rgn);
        return rgn.Handle;
    }

    [Export]
    public static uint ExtCreateRegion(uint lpXform, uint nCount, uint lpRgnData)
    {
        if (lpRgnData == 0 || nCount < 32)
        {
            return 0;
        }

        uint count = M.Read32(lpRgnData + 8);
        var rects = new List<GdiRect>((int)count);
        for (uint i = 0; i < count && 32 + ((i + 1) * 16) <= nCount; i++)
        {
            var r = ReadRect(lpRgnData + 32 + (i * 16)).Normalized();
            if (!r.IsEmpty)
            {
                rects.Add(r);
            }
        }

        var rgn = new GdiRegion(rects);
        rgn.Handle = E.Handles.Add(rgn);
        return rgn.Handle;
    }
}
