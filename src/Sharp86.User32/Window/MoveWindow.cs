using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Moves and resizes a window.</summary>
[Dll("user32.dll")]
public static class MoveWindow
{
    public static bool Call(uint hwnd, int x, int y, int width, int height, bool repaint) => Win(hwnd) is { } w ? SetWindowPosCore(w, 0, x, y, width, height, SWP_NOZORDER | SWP_NOACTIVATE | (repaint ? 0 : SWP_NOREDRAW)) : FailB(ERROR_INVALID_WINDOW_HANDLE);
}
