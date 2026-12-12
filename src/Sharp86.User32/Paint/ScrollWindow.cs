using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Scrolls a window's client area (it is repainted completely).</summary>
[Dll("user32.dll")]
public static class ScrollWindow
{
    public static bool Call(uint hwnd, int dx, int dy, uint rect, uint clip)
    {
        if (Win(hwnd) is not { } w) return false;
        Invalidate(w, null, true);
        return true;
    }
}
