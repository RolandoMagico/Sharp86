using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class CloseFigure
{
    public static bool Call(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.PathOpen || dc.PathPoints.Count == 0) return false;
        var last = dc.PathPoints[^1];
        last.Type |= PT_CLOSEFIGURE;
        dc.PathPoints[^1] = last;
        return true;
    }
}
