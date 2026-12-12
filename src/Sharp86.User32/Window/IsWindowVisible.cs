using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Checks whether a window and all its parents have WS_VISIBLE.</summary>
[Dll("user32.dll")]
public static class IsWindowVisible
{
    public static bool Call(uint hwnd) => hwnd == DesktopHandle || Win(hwnd) is { } w && ReallyVisible(w);
}
