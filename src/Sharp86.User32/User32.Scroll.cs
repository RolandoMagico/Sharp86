using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>user32.dll: scroll bars.</summary>
public static partial class User32
{
    /// <summary>Enables or disables scroll bar arrows.</summary>
    [Export]
    public static bool EnableScrollBar(uint hwnd, uint bar, uint arrows) => true;

    /// <summary>Returns details of a scroll bar (not available headless).</summary>
    [Export]
    public static bool GetScrollBarInfo(uint hwnd, int obj, uint info) => false;

    /// <summary>Returns range, page size and position of a scroll bar.</summary>
    [Export]
    public static bool GetScrollInfo(uint hwnd, int bar, uint info)
    {
        var w = Win(hwnd);
        if (w == null || bar < 0 || bar > 2)
        {
            return false;
        }

        var s = w.Scroll[bar];
        uint mask = M.Read32(info + 4);
        if ((mask & 0x1) != 0)
        {
            M.Write32(info + 8, (uint)s.Min);
            M.Write32(info + 12, (uint)s.Max);
        }

        if ((mask & 0x2) != 0)
        {
            M.Write32(info + 16, (uint)s.Page);
        }

        if ((mask & 0x4) != 0)
        {
            M.Write32(info + 20, (uint)s.Pos);
        }

        if ((mask & 0x10) != 0)
        {
            M.Write32(info + 24, (uint)s.Pos);
        }

        return true;
    }

    /// <summary>Returns the position of a scroll bar.</summary>
    [Export]
    public static int GetScrollPos(uint hwnd, int bar) => Win(hwnd) is { } w && bar >= 0 && bar <= 2 ? w.Scroll[bar].Pos : 0;

    /// <summary>Returns the range of a scroll bar.</summary>
    [Export]
    public static bool GetScrollRange(uint hwnd, int bar, uint pMin, uint pMax)
    {
        var w = Win(hwnd);
        if (w == null || bar < 0 || bar > 2)
        {
            return false;
        }

        M.Write32(pMin, (uint)w.Scroll[bar].Min);
        M.Write32(pMax, (uint)w.Scroll[bar].Max);
        return true;
    }

    /// <summary>Sets range, page size and position of a scroll bar.</summary>
    [Export]
    public static int SetScrollInfo(uint hwnd, int bar, uint info, bool redraw)
    {
        var w = Win(hwnd);
        if (w == null || bar < 0 || bar > 2)
        {
            return 0;
        }

        var s = w.Scroll[bar];

        // SCROLLINFO: cbSize, fMask, nMin, nMax, nPage, nPos, nTrackPos
        uint mask = M.Read32(info + 4);
        if ((mask & 0x1) != 0)
        {
            s.Min = (int)M.Read32(info + 8);
            s.Max = (int)M.Read32(info + 12);
        }

        if ((mask & 0x2) != 0)
        {
            s.Page = (int)M.Read32(info + 16);
        }

        if ((mask & 0x4) != 0)
        {
            s.Pos = (int)M.Read32(info + 20);
        }

        int maxPos = s.Max - Math.Max(s.Page - 1, 0);
        s.Pos = Math.Clamp(s.Pos, s.Min, Math.Max(s.Min, maxPos));
        return s.Pos;
    }

    /// <summary>Sets the position of a scroll bar and returns the old one.</summary>
    [Export]
    public static int SetScrollPos(uint hwnd, int bar, int pos, bool redraw)
    {
        var w = Win(hwnd);
        if (w == null || bar < 0 || bar > 2)
        {
            return 0;
        }

        var s = w.Scroll[bar];
        int old = s.Pos;
        s.Pos = Math.Clamp(pos, Math.Min(s.Min, s.Max), Math.Max(s.Min, s.Max));
        return old;
    }

    /// <summary>Sets the range of a scroll bar.</summary>
    [Export]
    public static bool SetScrollRange(uint hwnd, int bar, int min, int max, bool redraw)
    {
        var w = Win(hwnd);
        if (w == null || bar < 0 || bar > 2)
        {
            return false;
        }

        var s = w.Scroll[bar];
        s.Min = min;
        s.Max = max;
        s.Pos = Math.Clamp(s.Pos, Math.Min(min, max), Math.Max(min, max));
        return true;
    }

    /// <summary>Shows or hides the scroll bars of a window (the client area changes accordingly).</summary>
    [Export]
    public static bool ShowScrollBar(uint hwnd, int bar, bool show)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return false;
        }

        uint bits = bar switch { 0 => WS_HSCROLL, 1 => WS_VSCROLL, 3 => WS_HSCROLL | WS_VSCROLL, _ => 0 };
        if (bits != 0)
        {
            w.Style = show ? w.Style | bits : w.Style & ~bits;
            EnsureSurface(w);
        }

        return true;
    }
}
