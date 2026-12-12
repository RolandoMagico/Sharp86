using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sets the position of a scroll bar and returns the old one.</summary>
[Dll("user32.dll")]
public static class SetScrollPos
{
    public static int Call(uint hwnd, int bar, int pos, bool redraw)
    {
        var w = Win(hwnd);
        if (w == null || bar < 0 || bar > 2) return 0;
        var s = w.Scroll[bar];
        int old = s.Pos;
        s.Pos = Math.Clamp(pos, Math.Min(s.Min, s.Max), Math.Max(s.Min, s.Max));
        return old;
    }
}
