using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Reads a window value (GWL_* or window extra bytes).</summary>
[Dll("user32.dll")]
public static class GetWindowLongA
{
    public static uint Call(uint hwnd, int index) => Win(hwnd) is { } w ? GetLong(w, index) : Fail(ERROR_INVALID_WINDOW_HANDLE);
}
