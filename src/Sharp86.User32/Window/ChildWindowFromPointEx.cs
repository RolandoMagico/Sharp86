using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the child window at a client position.</summary>
[Dll("user32.dll")]
public static class ChildWindowFromPointEx
{
    public static uint Call(uint hwnd, int x, int y, uint flags) => ChildWindowFromPoint.Call(hwnd, x, y);
}
