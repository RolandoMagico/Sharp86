using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sets the range of a scroll bar.</summary>
[Dll("user32.dll")]
public static class SetScrollRange
{
    public static bool Call(uint hwnd, int bar, int min, int max, bool redraw)
    {
        var w = Win(hwnd);
        if (w == null || bar < 0 || bar > 2) return false;
        var s = w.Scroll[bar];
        s.Min = min;
        s.Max = max;
        s.Pos = Math.Clamp(s.Pos, Math.Min(min, max), Math.Max(min, max));
        return true;
    }
}
