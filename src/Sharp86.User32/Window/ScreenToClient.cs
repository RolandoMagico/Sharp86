using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Converts a point from screen to client coordinates.</summary>
[Dll("user32.dll")]
public static class ScreenToClient
{
    public static bool Call(uint hwnd, uint pt)
    {
        var w = Win(hwnd);
        if (w == null) return hwnd == DesktopHandle;
        var (x, y) = ClientOrigin(w);
        M.Write32(pt, (uint)((int)M.Read32(pt) - x));
        M.Write32(pt + 4, (uint)((int)M.Read32(pt + 4) - y));
        return true;
    }
}
