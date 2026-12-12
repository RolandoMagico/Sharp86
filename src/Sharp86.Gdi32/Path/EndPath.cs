using Sharp86.Runtime;
using static Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.Gdi32;

[Dll("gdi32.dll")]
public static class EndPath
{
    public static bool Call(uint hdc)
    {
        var dc = GetDc(hdc);
        if (dc == null || !dc.PathOpen) return false;
        dc.PathOpen = false;
        dc.PathReady = true;
        return true;
    }
}
