using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Converts a client rectangle into the window rectangle for a style and extended style.</summary>
[Dll("user32.dll")]
public static class AdjustWindowRectEx
{
    public static bool Call(uint rect, uint style, bool menu, uint exStyle)
    {
        if ((style & (WS_POPUP | WS_CHILD)) == 0) style |= WS_CAPTION;
        var (l, t, r, b) = NcInsets(style & ~(WS_VSCROLL | WS_HSCROLL), exStyle, menu);
        var rc = G.ReadRect(rect);
        G.WriteRect(rect, new(rc.Left - l, rc.Top - t, rc.Right + r, rc.Bottom + b));
        return true;
    }
}
