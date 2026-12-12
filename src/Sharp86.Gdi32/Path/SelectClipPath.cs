using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class SelectClipPath
{
    public static bool Call(uint hdc, int mode)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.PathReady) return false;
        var contours = ExtractPathContours(dc).Select(c => c.pts).ToArray();
        uint hrgn = CreatePolygonRgn.RasterizeContours(contours, dc.S.PolyFillMode);
        int res = ExtSelectClipRgn.Call(hdc, hrgn, mode);
        DeleteObject.Call(hrgn);
        dc.PathReady = false;
        dc.PathPoints.Clear();
        return res != RGN_ERROR;
    }
}
