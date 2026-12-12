using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreatePolygonRgn
{
    public static uint Call(uint pPts, int cPoints, int fillMode)
    {
        if (pPts == 0 || cPoints < 3) return 0;
        var poly = new GdiPoint[cPoints];
        for (int i = 0; i < cPoints; i++) poly[i] = ReadPoint(pPts + (uint)i * 8);
        return RasterizeContours([poly], fillMode);
    }

    public static uint RasterizeContours(GdiPoint[][] contours, int fillMode)
    {
        int minY = int.MaxValue, maxY = int.MinValue;
        foreach (var c in contours)
            foreach (var p in c) { if (p.Y < minY) minY = p.Y; if (p.Y > maxY) maxY = p.Y; }
        if (minY >= maxY) { var empty = new GdiRegion(); empty.Handle = E.Handles.Add(empty); return empty.Handle; }

        var rgn = RasterizeScanlineRegion(minY, maxY, y =>
        {
            var edges = new List<(int x, int dir)>();
            foreach (var c in contours)
                for (int i = 0; i < c.Length; i++)
                {
                    var a = c[i]; var b = c[(i + 1) % c.Length];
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
}
