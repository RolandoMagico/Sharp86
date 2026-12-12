using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Changes position, size, z-order and visibility of a window.</summary>
[Dll("user32.dll")]
public static class SetWindowPos
{
    public static bool Call(uint hwnd, uint after, int x, int y, int cx, int cy, uint flags) => Win(hwnd) is { } w ? SetWindowPosCore(w, after, x, y, cx, cy, flags) : FailB(ERROR_INVALID_WINDOW_HANDLE);
}
