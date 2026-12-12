using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Checks whether a window is minimized.</summary>
[Dll("user32.dll")]
public static class IsIconic
{
    public static bool Call(uint hwnd) => Win(hwnd) is { } w && (w.Style & WS_MINIMIZE) != 0;
}
