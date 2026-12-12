using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Checks whether a handle is an existing window.</summary>
[Dll("user32.dll")]
public static class IsWindow
{
    public static bool Call(uint hwnd) => Win(hwnd) != null || hwnd == DesktopHandle;
}
