using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class FrameRgn
{
    public static bool Call(uint hdc, uint hrgn, uint hbr, int w, int h)
    {
        var dc = GetDc(hdc);
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        var br = E.Handles.Get<GdiBrush>(hbr);
        if (dc == null || rgn == null || br == null || w < 0 || h < 0) return false;
        var oldBrush = dc.S.Brush;
        dc.S.Brush = br;
        var b = rgn.Bounds;
        for (int y = b.Top; y < b.Bottom; y++)
            for (int x = b.Left; x < b.Right; x++)
            {
                if (!rgn.ContainsPoint(x, y)) continue;
                bool edge = !rgn.ContainsPoint(x - w, y) || !rgn.ContainsPoint(x + w, y)
                         || !rgn.ContainsPoint(x, y - h) || !rgn.ContainsPoint(x, y + h);
                if (edge && IsPointVisible(dc, x, y) && SampleBrush(dc, x, y, out uint col))
                    PutPixelRaw(dc, x, y, col, useRop2: true);
            }
        dc.S.Brush = oldBrush;
        return true;
    }
}
