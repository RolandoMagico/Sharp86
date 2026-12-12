using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Checks whether a point lies in a rectangle.</summary>
[Dll("user32.dll")]
public static class PtInRect
{
    public static bool Call(uint rect, int x, int y) => rect != 0 && G.ReadRect(rect).Contains(x, y);
}
