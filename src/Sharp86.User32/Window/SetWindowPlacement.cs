using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sets the show state and normal position of a window.</summary>
[Dll("user32.dll")]
public static class SetWindowPlacement
{
    public static bool Call(uint hwnd, uint p)
    {
        var w = Win(hwnd);
        if (w == null) return FailB(ERROR_INVALID_WINDOW_HANDLE);
        var r = G.ReadRect(p + 28);
        SetWindowPosCore(w, 0, r.Left, r.Top, r.Width, r.Height, SWP_NOZORDER | SWP_NOACTIVATE);
        ShowWindowCore(w, (int)M.Read32(p + 8));
        return true;
    }
}
