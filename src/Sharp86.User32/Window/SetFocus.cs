using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Gives the keyboard focus to a window (WM_KILLFOCUS/WM_SETFOCUS).</summary>
[Dll("user32.dll")]
public static class SetFocus
{
    public static uint Call(uint hwnd) => hwnd == 0 || Win(hwnd) != null ? SetFocusCore(hwnd) : Fail(ERROR_INVALID_WINDOW_HANDLE);
}
