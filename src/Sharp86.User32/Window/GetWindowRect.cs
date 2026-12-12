using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns a window's rectangle in screen coordinates.</summary>
[Dll("user32.dll")]
public static class GetWindowRect
{
    public static bool Call(uint hwnd, uint rect)
    {
        if (hwnd == DesktopHandle || hwnd == 0) { G.WriteRect(rect, new(0, 0, 1920, 1080)); return true; }
        var w = Win(hwnd);
        if (w == null) return FailB(ERROR_INVALID_WINDOW_HANDLE);
        var (x, y) = WindowOrigin(w);
        G.WriteRect(rect, new(x, y, x + w.Width, y + w.Height));
        return true;
    }
}
