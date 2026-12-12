using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class FillPath
{
    public static bool Call(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.PathReady) return false;
        var contours = ExtractPathContours(dc).Select(c => c.pts).ToArray();
        FillPolygonDevice(dc, contours, dc.S.PolyFillMode);
        dc.PathReady = false;
        dc.PathPoints.Clear();
        return true;
    }
}
