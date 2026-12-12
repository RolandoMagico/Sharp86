using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sends WM_PAINT immediately if the window has an update region.</summary>
[Dll("user32.dll")]
public static class UpdateWindow
{
    public static bool Call(uint hwnd)
    {
        var w = Win(hwnd);
        if (w == null) return FailB(ERROR_INVALID_WINDOW_HANDLE);
        if (w.NeedsPaint && ReallyVisible(w)) Send(w, WM_PAINT, 0, 0);
        return true;
    }
}
