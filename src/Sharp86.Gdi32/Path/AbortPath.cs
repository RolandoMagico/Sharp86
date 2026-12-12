using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class AbortPath
{
    public static bool Call(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        dc.PathOpen = false;
        dc.PathReady = false;
        dc.PathPoints.Clear();
        return true;
    }
}
