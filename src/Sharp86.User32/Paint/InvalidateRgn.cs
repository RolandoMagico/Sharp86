using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Adds a region to the update region (the whole client area is invalidated).</summary>
[Dll("user32.dll")]
public static class InvalidateRgn
{
    public static bool Call(uint hwnd, uint rgn, bool erase) => InvalidateRect.Call(hwnd, 0, erase);
}
