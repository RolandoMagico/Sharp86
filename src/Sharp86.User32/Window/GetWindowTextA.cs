using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Copies the title or text of a window (WM_GETTEXT).</summary>
[Dll("user32.dll")]
public static class GetWindowTextA
{
    public static int Call(uint hwnd, uint buf, int max)
    {
        var w = Win(hwnd);
        if (w == null || max <= 0) return 0;
        return (int)Send(w, WM_GETTEXT, (uint)max, buf, false);
    }
}
