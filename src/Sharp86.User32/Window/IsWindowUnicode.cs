using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Checks whether a window procedure expects UTF-16 text.</summary>
[Dll("user32.dll")]
public static class IsWindowUnicode
{
    public static bool Call(uint hwnd) => Win(hwnd) is { } w && w.Wide;
}
