using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Destroys a window, its children and owned windows (WM_DESTROY, WM_NCDESTROY).</summary>
[Dll("user32.dll")]
public static class DestroyWindow
{
    public static bool Call(uint hwnd)
    {
        var w = Win(hwnd);
        if (w == null) return FailB(ERROR_INVALID_WINDOW_HANDLE);
        DestroyWindowCore(w);
        return true;
    }
}
