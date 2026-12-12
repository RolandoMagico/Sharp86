using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Assigns a menu bar to a window (the client area shrinks by the menu height).</summary>
[Dll("user32.dll")]
public static class SetMenu
{
    public static bool Call(uint hwnd, uint menu)
    {
        var w = Win(hwnd);
        if (w == null || w.IsChildWindow) return FailB(ERROR_INVALID_WINDOW_HANDLE);
        w.Menu = menu;
        EnsureSurface(w);
        Send(w, WM_SIZE, 0, (uint)(w.ClientWidth & 0xFFFF) | ((uint)w.ClientHeight << 16));
        return true;
    }
}
