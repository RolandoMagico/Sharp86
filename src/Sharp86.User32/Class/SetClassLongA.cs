using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Changes a value of a window's class (GCL_*, or class extra bytes).</summary>
[Dll("user32.dll")]
public static class SetClassLongA
{
    public static uint Call(uint hwnd, int index, uint value) => Win(hwnd) is { } w ? SetClassLongCore(w.Class, index, value) : Fail(ERROR_INVALID_WINDOW_HANDLE);
}
