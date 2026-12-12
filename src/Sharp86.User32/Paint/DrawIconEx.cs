using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Draws an icon (icons have no image headless).</summary>
[Dll("user32.dll")]
public static class DrawIconEx
{
    public static bool Call(uint hdc, int x, int y, uint icon, int cx, int cy, uint step, uint brush, uint flags) => true;
}
