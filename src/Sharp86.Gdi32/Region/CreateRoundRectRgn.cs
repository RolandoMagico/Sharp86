using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CreateRoundRectRgn
{
    public static uint Call(int x1, int y1, int x2, int y2, int w, int h)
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
}
