using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Prepares painting: returns a DC, erases the background (WM_ERASEBKGND) and validates the window.</summary>
[Dll("user32.dll")]
public static class BeginPaint
{
    public static uint Call(uint hwnd, uint ps) => Win(hwnd) is { } w ? BeginPaintCore(w, ps) : 0;
}
