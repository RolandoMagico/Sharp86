using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Removes a region from the update region (everything is validated).</summary>
[Dll("user32.dll")]
public static class ValidateRgn
{
    public static bool Call(uint hwnd, uint rgn) => ValidateRect.Call(hwnd, 0);
}
