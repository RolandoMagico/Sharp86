using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class BeginPath
{
    public static bool Call(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null) return false;
        dc.PathPoints.Clear();
        dc.PathOpen = true;
        dc.PathReady = false;
        return true;
    }
}
