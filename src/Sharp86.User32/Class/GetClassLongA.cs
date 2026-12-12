using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Reads a value of a window's class (GCL_*, or class extra bytes).</summary>
[Dll("user32.dll")]
public static class GetClassLongA
{
    public static uint Call(uint hwnd, int index) => Win(hwnd) is { } w ? GetClassLongCore(w.Class, index) : Fail(ERROR_INVALID_WINDOW_HANDLE);
}
