using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateEllipticRgn
{
    public static uint Call(int x1, int y1, int x2, int y2)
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
}
