using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Reads a 16-bit value from the window extra bytes.</summary>
[Dll("user32.dll")]
public static class GetWindowWord
{
    public static uint Call(uint hwnd, int index) => Win(hwnd) is { } w ? (index >= 0 && index + 2 <= w.Extra.Length ? BitConverter.ToUInt16(w.Extra, index) : GetLong(w, index) & 0xFFFF) : 0;
}
