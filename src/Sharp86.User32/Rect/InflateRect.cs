using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Grows (or shrinks) a rectangle on all sides.</summary>
[Dll("user32.dll")]
public static class InflateRect
{
    public static bool Call(uint rect, int dx, int dy)
    {
        if (rect == 0) return false;
        var r = G.ReadRect(rect);
        G.WriteRect(rect, new(r.Left - dx, r.Top - dy, r.Right + dx, r.Bottom + dy));
        return true;
    }
}
