using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns range, page size and position of a scroll bar.</summary>
[Dll("user32.dll")]
public static class GetScrollInfo
{
    public static bool Call(uint hwnd, int bar, uint info)
    {
        var w = Win(hwnd);
        if (w == null || bar < 0 || bar > 2) return false;
        var s = w.Scroll[bar];
        uint mask = M.Read32(info + 4);
        if ((mask & 0x1) != 0) { M.Write32(info + 8, (uint)s.Min); M.Write32(info + 12, (uint)s.Max); }
        if ((mask & 0x2) != 0) M.Write32(info + 16, (uint)s.Page);
        if ((mask & 0x4) != 0) M.Write32(info + 20, (uint)s.Pos);
        if ((mask & 0x10) != 0) M.Write32(info + 24, (uint)s.Pos);
        return true;
    }
}
