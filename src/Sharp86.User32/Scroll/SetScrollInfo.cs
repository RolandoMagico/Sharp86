using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sets range, page size and position of a scroll bar.</summary>
[Dll("user32.dll")]
public static class SetScrollInfo
{
    public static int Call(uint hwnd, int bar, uint info, bool redraw)
    {
        var w = Win(hwnd);
        if (w == null || bar < 0 || bar > 2) return 0;
        var s = w.Scroll[bar];
        // SCROLLINFO: cbSize, fMask, nMin, nMax, nPage, nPos, nTrackPos
        uint mask = M.Read32(info + 4);
        if ((mask & 0x1) != 0) { s.Min = (int)M.Read32(info + 8); s.Max = (int)M.Read32(info + 12); }
        if ((mask & 0x2) != 0) s.Page = (int)M.Read32(info + 16);
        if ((mask & 0x4) != 0) s.Pos = (int)M.Read32(info + 20);
        int maxPos = s.Max - Math.Max(s.Page - 1, 0);
        s.Pos = Math.Clamp(s.Pos, s.Min, Math.Max(s.Min, maxPos));
        return s.Pos;
    }
}
