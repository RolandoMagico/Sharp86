using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Moves a rectangle.</summary>
[Dll("user32.dll")]
public static class OffsetRect
{
    public static bool Call(uint rect, int dx, int dy)
    {
        if (rect == 0) return false;
        G.WriteRect(rect, G.ReadRect(rect).Offset(dx, dy));
        return true;
    }
}
