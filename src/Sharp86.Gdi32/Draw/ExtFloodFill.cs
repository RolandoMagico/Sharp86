using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class ExtFloodFill
{
    public const uint FLOODFILLBORDER = 0, FLOODFILLSURFACE = 1;

    public static bool Call(uint hdc, int x, int y, uint color, uint type)
    {
        var dc = GetDc(hdc);
        if (dc == null || dc.S.Brush.IsNull) return false;
        var dp = dc.LpToDp(x, y);
        if (!IsPointVisible(dc, dp.X, dp.Y)) return false;

        uint target = ColorRefToBgra(color) & 0x00FFFFFFu;
        uint seed = dc.Surface.GetPixelBgra(dp.X, dp.Y) & 0x00FFFFFFu;
        if (type == FLOODFILLBORDER && seed == target) return false;
        if (type == FLOODFILLSURFACE && seed != target) return false;

        int w = dc.Surface.Width, h = dc.Surface.Height;
        var visited = new bool[w * h];
        var q = new Queue<(int x, int y)>();
        q.Enqueue((dp.X, dp.Y));
        visited[dp.Y * w + dp.X] = true;

        while (q.Count > 0)
        {
            var (cx, cy) = q.Dequeue();
            if (SampleBrush(dc, cx, cy, out uint col))
                PutPixelRaw(dc, cx, cy, col, useRop2: true);
            Span<(int nx, int ny)> neighbors = [(cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)];
            foreach (var (nx, ny) in neighbors)
            {
                if ((uint)nx >= (uint)w || (uint)ny >= (uint)h) continue;
                int idx = ny * w + nx;
                if (visited[idx] || !IsPointVisible(dc, nx, ny)) continue;
                uint px = dc.Surface.GetPixelBgra(nx, ny) & 0x00FFFFFFu;
                bool match = type == FLOODFILLBORDER ? px != target : px == target;
                if (match) { visited[idx] = true; q.Enqueue((nx, ny)); }
            }
        }
        return true;
    }
}
