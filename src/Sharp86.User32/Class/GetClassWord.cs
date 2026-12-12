using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Reads a 16-bit value of a window's class (GCW_ATOM or class extra bytes).</summary>
[Dll("user32.dll")]
public static class GetClassWord
{
    public static uint Call(uint hwnd, int index) => Win(hwnd) is { } w ? GetClassLongCore(w.Class, index) & 0xFFFF : Fail(ERROR_INVALID_WINDOW_HANDLE);
}
