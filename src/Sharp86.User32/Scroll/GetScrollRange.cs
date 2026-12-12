using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the range of a scroll bar.</summary>
[Dll("user32.dll")]
public static class GetScrollRange
{
    public static bool Call(uint hwnd, int bar, uint pMin, uint pMax)
    {
        var w = Win(hwnd);
        if (w == null || bar < 0 || bar > 2) return false;
        M.Write32(pMin, (uint)w.Scroll[bar].Min);
        M.Write32(pMax, (uint)w.Scroll[bar].Max);
        return true;
    }
}
