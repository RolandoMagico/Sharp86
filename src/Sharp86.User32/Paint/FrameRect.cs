using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Draws a one-pixel frame with a brush.</summary>
[Dll("user32.dll")]
public static class FrameRect
{
    public static int Call(uint hdc, uint rect, uint brush)
    {
        var r = G.ReadRect(rect);
        if (r.IsEmpty) return 1;
        FillRectCore(hdc, new(r.Left, r.Top, r.Right, r.Top + 1), brush);
        FillRectCore(hdc, new(r.Left, r.Bottom - 1, r.Right, r.Bottom), brush);
        FillRectCore(hdc, new(r.Left, r.Top, r.Left + 1, r.Bottom), brush);
        FillRectCore(hdc, new(r.Right - 1, r.Top, r.Right, r.Bottom), brush);
        return 1;
    }
}
