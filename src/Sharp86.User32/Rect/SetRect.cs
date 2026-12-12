using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sets the coordinates of a rectangle.</summary>
[Dll("user32.dll")]
public static class SetRect
{
    public static bool Call(uint rect, int left, int top, int right, int bottom)
    {
        if (rect == 0) return false;
        G.WriteRect(rect, new(left, top, right, bottom));
        return true;
    }
}
