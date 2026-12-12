using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Scrolls pixels in a DC (not supported; the window is repainted instead).</summary>
[Dll("user32.dll")]
public static class ScrollDC
{
    public static bool Call(uint hdc, int dx, int dy, uint scroll, uint clip, uint rgnUpdate, uint rectUpdate) => true;
}
