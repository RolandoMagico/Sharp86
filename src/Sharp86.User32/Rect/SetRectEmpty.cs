using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sets a rectangle to all zeros.</summary>
[Dll("user32.dll")]
public static class SetRectEmpty
{
    public static bool Call(uint rect)
    {
        if (rect == 0) return false;
        G.WriteRect(rect, default);
        return true;
    }
}
