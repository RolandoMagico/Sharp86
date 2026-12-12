using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the DPI of a window (96 = 100 %).</summary>
[Dll("user32.dll")]
public static class GetDpiForWindow
{
    public static uint Call(uint hwnd) => 96;
}
