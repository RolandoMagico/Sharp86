using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Adds a rectangle (or the whole client area) to the update region; WM_PAINT follows.</summary>
[Dll("user32.dll")]
public static class InvalidateRect
{
    public static bool Call(uint hwnd, uint rect, bool erase)
    {
        G.GdiRect? r = rect != 0 ? G.ReadRect(rect) : null;
        if (hwnd == 0) { foreach (var w in AllWindows()) Invalidate(w, null, erase); return true; }
        var win = Win(hwnd);
        if (win == null) return FailB(ERROR_INVALID_WINDOW_HANDLE);
        Invalidate(win, r, erase);
        return true;
    }
}
