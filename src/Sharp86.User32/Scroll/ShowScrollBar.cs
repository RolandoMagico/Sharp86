using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Shows or hides the scroll bars of a window (the client area changes accordingly).</summary>
[Dll("user32.dll")]
public static class ShowScrollBar
{
    public static bool Call(uint hwnd, int bar, bool show)
    {
        var w = Win(hwnd);
        if (w == null) return false;
        uint bits = bar switch { 0 => WS_HSCROLL, 1 => WS_VSCROLL, 3 => WS_HSCROLL | WS_VSCROLL, _ => 0 };
        if (bits != 0)
        {
            w.Style = show ? w.Style | bits : w.Style & ~bits;
            EnsureSurface(w);
        }
        return true;
    }
}
