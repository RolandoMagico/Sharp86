using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the size of a window's client area (left/top are 0).</summary>
[Dll("user32.dll")]
public static class GetClientRect
{
    public static bool Call(uint hwnd, uint rect)
    {
        if (hwnd == DesktopHandle) { G.WriteRect(rect, new(0, 0, 1920, 1080)); return true; }
        var w = Win(hwnd);
        if (w == null) return FailB(ERROR_INVALID_WINDOW_HANDLE);
        G.WriteRect(rect, ClientRect(w));
        return true;
    }
}
