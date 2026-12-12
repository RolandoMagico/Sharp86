using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Scrolls a window's client area (it is repainted completely).</summary>
[Dll("user32.dll")]
public static class ScrollWindowEx
{
    public static int Call(uint hwnd, int dx, int dy, uint rect, uint clip, uint rgnUpdate, uint rectUpdate, uint flags)
    {
        var w = Win(hwnd);
        if (w == null) return 0;
        Invalidate(w, null, (flags & 0x4) != 0);
        if (rectUpdate != 0) G.WriteRect(rectUpdate, ClientRect(w));
        return 2;
    }
}
