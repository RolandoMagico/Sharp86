using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>AdjustWindowRectEx for a DPI (always 96).</summary>
[Dll("user32.dll")]
public static class AdjustWindowRectExForDpi
{
    public static bool Call(uint rect, uint style, bool menu, uint exStyle, uint dpi) => AdjustWindowRectEx.Call(rect, style, menu, exStyle);
}
