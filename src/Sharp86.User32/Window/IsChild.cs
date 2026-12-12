using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Checks whether a window is a (direct or indirect) child of another.</summary>
[Dll("user32.dll")]
public static class IsChild
{
    public static bool Call(uint parent, uint hwnd) => Win(hwnd) is { } w && w.IsChildWindow && Tree(Win(parent) ?? w).Contains(w) && parent != hwnd;
}
