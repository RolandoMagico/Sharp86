using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class InvertRgn
{
    public static bool Call(uint hdc, uint hrgn)
    {
        var dc = GetDc(hdc);
        var rgn = E.Handles.Get<GdiRegion>(hrgn);
        if (dc == null || rgn == null) return false;
        foreach (var r in rgn.Rects)
        {
            var clamped = r.Intersect(new(0, 0, dc.Surface.Width, dc.Surface.Height));
            for (int y = clamped.Top; y < clamped.Bottom; y++)
                for (int x = clamped.Left; x < clamped.Right; x++)
                    if (IsPointVisible(dc, x, y))
                        dc.Surface.SetPixelBgra(x, y, 0xFF000000u | (~dc.Surface.GetPixelBgra(x, y) & 0x00FFFFFFu));
        }
        return true;
    }
}
