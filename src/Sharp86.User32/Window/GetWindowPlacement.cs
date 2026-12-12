using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the show state and normal position of a window.</summary>
[Dll("user32.dll")]
public static class GetWindowPlacement
{
    public static bool Call(uint hwnd, uint p)
    {
        var w = Win(hwnd);
        if (w == null) return FailB(ERROR_INVALID_WINDOW_HANDLE);
        // WINDOWPLACEMENT: length, flags, showCmd, ptMinPosition, ptMaxPosition, rcNormalPosition
        M.Write32(p + 4, 0);
        M.Write32(p + 8, (uint)(!w.Visible ? SW_HIDE : (w.Style & WS_MINIMIZE) != 0 ? SW_SHOWMINIMIZED : (w.Style & WS_MAXIMIZE) != 0 ? SW_MAXIMIZE : SW_SHOWNORMAL));
        for (uint i = 12; i < 28; i += 4) M.Write32(p + i, 0xFFFFFFFF);
        G.WriteRect(p + 28, new(w.X, w.Y, w.X + w.Width, w.Y + w.Height));
        return true;
    }
}
