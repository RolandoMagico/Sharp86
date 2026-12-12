using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Changes a window value (GWL_* or window extra bytes). Setting GWL_WNDPROC subclasses the window.</summary>
[Dll("user32.dll")]
public static class SetWindowLongA
{
    public static uint Call(uint hwnd, int index, uint value) => Win(hwnd) is { } w ? SetLong(w, index, value, false) : Fail(ERROR_INVALID_WINDOW_HANDLE);
}
