using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class FlattenPath
{
    public static bool Call(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.PathReady) return false;
        var contours = ExtractPathContours(dc);
        dc.PathPoints.Clear();
        foreach (var (pts, closed) in contours) RecordPathPolyline(dc, pts, closed, moveFirst: true);
        return true;
    }
}
