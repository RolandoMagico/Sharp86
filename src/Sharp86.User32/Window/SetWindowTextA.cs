using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sets the title or text of a window (WM_SETTEXT).</summary>
[Dll("user32.dll")]
public static class SetWindowTextA
{
    public static bool Call(uint hwnd, uint text) => Win(hwnd) is { } w ? Send(w, WM_SETTEXT, 0, text, false) != 0 : FailB(ERROR_INVALID_WINDOW_HANDLE);
}
