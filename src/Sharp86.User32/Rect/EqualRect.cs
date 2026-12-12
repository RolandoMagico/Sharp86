using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Compares two rectangles.</summary>
[Dll("user32.dll")]
public static class EqualRect
{
    public static bool Call(uint a, uint b) => a != 0 && b != 0 && G.ReadRect(a) == G.ReadRect(b);
}
