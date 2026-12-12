using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the child window at a client position (or the window itself).</summary>
[Dll("user32.dll")]
public static class ChildWindowFromPoint
{
    public static uint Call(uint hwnd, int x, int y)
    {
        var w = Win(hwnd);
        if (w == null) return 0;
        if (x < 0 || y < 0 || x >= w.ClientWidth || y >= w.ClientHeight) return 0;
        foreach (var c in w.Children)
            if (x >= c.X && y >= c.Y && x < c.X + c.Width && y < c.Y + c.Height) return c.Handle;
        return hwnd;
    }
}
