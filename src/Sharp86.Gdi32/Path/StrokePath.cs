using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class StrokePath
{
    public static bool Call(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.PathReady) return false;
        foreach (var (pts, closed) in ExtractPathContours(dc))
            DrawPolylineDevice(dc, pts, closed);
        dc.PathReady = false;
        dc.PathPoints.Clear();
        return true;
    }
}
