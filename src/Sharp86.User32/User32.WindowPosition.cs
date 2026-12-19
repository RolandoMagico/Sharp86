using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: geometry, moving and showing windows.</content>
public static partial class User32
{
    /// <summary>Screen position of the window's top-left corner.</summary>
    public static (int X, int Y) WindowOrigin(Window w)
    {
        if (!w.IsChildWindow)
        {
            return (w.X, w.Y);
        }

        var (px, py) = ClientOrigin(w.Parent!);
        return (px + w.X, py + w.Y);
    }

    /// <summary>Screen position of the window's client area.</summary>
    public static (int X, int Y) ClientOrigin(Window w)
    {
        var (x, y) = WindowOrigin(w);
        var i = w.Insets;
        return (x + i.L, y + i.T);
    }

    public static Gdi32.GdiRect ClientRect(Window w) => new(0, 0, w.ClientWidth, w.ClientHeight);

    // ------------------------------------------------------------------ showing, activating, moving

    public static bool ShowWindowCore(Window w, int cmd)
    {
        bool was = w.Visible;
        bool show = cmd != SW_HIDE;
        switch (cmd)
        {
            case SW_SHOWMINIMIZED or SW_MINIMIZE or SW_SHOWMINNOACTIVE or SW_FORCEMINIMIZE:
                w.Style = (w.Style | WS_MINIMIZE) & ~WS_MAXIMIZE; break;
            case SW_MAXIMIZE:
                w.Style = (w.Style | WS_MAXIMIZE) & ~WS_MINIMIZE; break;
            case SW_SHOWNORMAL or SW_RESTORE or SW_SHOWDEFAULT:
                w.Style &= ~(WS_MINIMIZE | WS_MAXIMIZE); break;
        }

        if (show != was)
        {
            Send(w, WM_SHOWWINDOW, show ? 1u : 0u, 0);
            if (w.Destroyed)
            {
                return was;
            }

            if (show)
            {
                w.Style |= WS_VISIBLE;
            }
            else
            {
                w.Style &= ~WS_VISIBLE;
            }

            if (show)
            {
                foreach (var d in Tree(w))
                {
                    Invalidate(d, null, true);
                }
            }
        }

        if (show && !w.IsChildWindow && cmd is not (SW_SHOWNA or SW_SHOWNOACTIVATE or SW_SHOWMINNOACTIVE))
        {
            Activate(w);
        }

        if (!show && Ui.Active == w.Handle)
        {
            Ui.Active = 0;
            var next = Ui.TopLevel.FirstOrDefault(t => t.Visible && t != w);
            if (next != null)
            {
                Activate(next);
            }
        }

        return was;
    }

    /// <summary>SetWindowPos: moves/resizes and sends WM_WINDOWPOSCHANGING/CHANGED (DefWindowProc turns it into WM_MOVE/WM_SIZE).</summary>
    public static bool SetWindowPosCore(Window w, uint after, int x, int y, int cx, int cy, uint flags)
    {
        if ((flags & SWP_NOMOVE) != 0)
        {
            x = w.X;
            y = w.Y;
        }

        if ((flags & SWP_NOSIZE) != 0)
        {
            cx = w.Width;
            cy = w.Height;
        }

        // WINDOWPOS: hwnd, hwndInsertAfter, x, y, cx, cy, flags
        uint wp = E.ProcessHeap.Alloc(28, true);
        uint[] f = [w.Handle, after, (uint)x, (uint)y, (uint)cx, (uint)cy, flags];
        for (int i = 0; i < f.Length; i++)
        {
            M.Write32(wp + ((uint)i * 4), f[i]);
        }

        try
        {
            Send(w, WM_WINDOWPOSCHANGING, 0, wp);
            if (w.Destroyed)
            {
                return false;
            }

            x = (int)M.Read32(wp + 8);
            y = (int)M.Read32(wp + 12);
            cx = Math.Max(0, (int)M.Read32(wp + 16));
            cy = Math.Max(0, (int)M.Read32(wp + 20));
            bool moved = x != w.X || y != w.Y, sized = cx != w.Width || cy != w.Height;
            w.X = x;
            w.Y = y;
            w.Width = cx;
            w.Height = cy;
            EnsureSurface(w);
            if ((flags & SWP_NOZORDER) == 0)
            {
                var list = w.IsChildWindow ? w.Parent!.Children : Ui.TopLevel;
                list.Remove(w);
                if (after == HWND_BOTTOM)
                {
                    list.Add(w);
                }
                else if (after is HWND_TOP or HWND_TOPMOST or HWND_NOTOPMOST || Win(after) is not { } a || !list.Contains(a))
                {
                    list.Insert(0, w);
                }
                else
                {
                    list.Insert(list.IndexOf(a) + 1, w);
                }
            }

            uint outFlags = flags | (moved ? 0 : SWP_NOMOVE) | (sized ? 0 : SWP_NOSIZE);
            M.Write32(wp + 24, outFlags);
            if ((flags & SWP_SHOWWINDOW) != 0)
            {
                ShowWindowCore(w, (flags & SWP_NOACTIVATE) != 0 ? SW_SHOWNA : SW_SHOW);
            }

            if ((flags & SWP_HIDEWINDOW) != 0)
            {
                ShowWindowCore(w, SW_HIDE);
            }

            Send(w, WM_WINDOWPOSCHANGED, 0, wp);
            if (sized && (flags & SWP_NOREDRAW) == 0)
            {
                Invalidate(w, null, true);
            }

            return true;
        }
        finally
        {
            E.ProcessHeap.Free(wp);
        }
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Shows or hides a window with an animation (shown/hidden immediately).</summary>
    [Export]
    public static bool AnimateWindow(uint hwnd, uint time, uint flags) => Win(hwnd) is { } w && (ShowWindowCore(w, (flags & 0x10000) != 0 ? SW_HIDE : SW_SHOW) | true);

    /// <summary>Moves a window to the top of the z-order (and activates a top-level window).</summary>
    [Export]
    public static bool BringWindowToTop(uint hwnd)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        if (!w.IsChildWindow)
        {
            Activate(w);
        }
        else
        {
            w.Parent!.Children.Remove(w);
            w.Parent.Children.Insert(0, w);
        }

        return true;
    }

    /// <summary>Converts a point from client to screen coordinates.</summary>
    [Export]
    public static bool ClientToScreen(uint hwnd, uint pt)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return hwnd == DesktopHandle;
        }

        var (x, y) = ClientOrigin(w);
        M.Write32(pt, (uint)((int)M.Read32(pt) + x));
        M.Write32(pt + 4, (uint)((int)M.Read32(pt + 4) + y));
        return true;
    }

    /// <summary>Minimizes a window (it is not destroyed).</summary>
    [Export]
    public static bool CloseWindow(uint hwnd) => Win(hwnd) is { } w && !ShowWindowCore(w, SW_MINIMIZE) | true;

    /// <summary>Returns the size of a window's client area (left/top are 0).</summary>
    [Export]
    public static bool GetClientRect(uint hwnd, uint rect)
    {
        if (hwnd == DesktopHandle)
        {
            Gdi32.WriteRect(rect, new(0, 0, 1920, 1080));
            return true;
        }

        var w = Win(hwnd);
        if (w == null)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        Gdi32.WriteRect(rect, ClientRect(w));
        return true;
    }

    /// <summary>Returns the show state and normal position of a window.</summary>
    [Export]
    public static bool GetWindowPlacement(uint hwnd, uint p)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        // WINDOWPLACEMENT: length, flags, showCmd, ptMinPosition, ptMaxPosition, rcNormalPosition
        M.Write32(p + 4, 0);
        M.Write32(p + 8, (uint)(!w.Visible ? SW_HIDE : (w.Style & WS_MINIMIZE) != 0 ? SW_SHOWMINIMIZED : (w.Style & WS_MAXIMIZE) != 0 ? SW_MAXIMIZE : SW_SHOWNORMAL));
        for (uint i = 12; i < 28; i += 4)
        {
            M.Write32(p + i, 0xFFFFFFFF);
        }

        Gdi32.WriteRect(p + 28, new(w.X, w.Y, w.X + w.Width, w.Y + w.Height));
        return true;
    }

    /// <summary>Returns a window's rectangle in screen coordinates.</summary>
    [Export]
    public static bool GetWindowRect(uint hwnd, uint rect)
    {
        if (hwnd == DesktopHandle || hwnd == 0)
        {
            Gdi32.WriteRect(rect, new(0, 0, 1920, 1080));
            return true;
        }

        var w = Win(hwnd);
        if (w == null)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        var (x, y) = WindowOrigin(w);
        Gdi32.WriteRect(rect, new(x, y, x + w.Width, y + w.Height));
        return true;
    }

    /// <summary>Checks whether a window is minimized.</summary>
    [Export]
    public static bool IsIconic(uint hwnd) => Win(hwnd) is { } w && (w.Style & WS_MINIMIZE) != 0;

    /// <summary>Checks whether a window is maximized.</summary>
    [Export]
    public static bool IsZoomed(uint hwnd) => Win(hwnd) is { } w && (w.Style & WS_MAXIMIZE) != 0;

    /// <summary>Converts points between the client coordinates of two windows.</summary>
    [Export]
    public static int MapWindowPoints(uint from, uint to, uint pts, uint count)
    {
        var (fx, fy) = Win(from) is { } f ? ClientOrigin(f) : (0, 0);
        var (tx, ty) = Win(to) is { } t ? ClientOrigin(t) : (0, 0);
        int dx = fx - tx, dy = fy - ty;
        for (uint i = 0; i < count * 2; i += 2)
        {
            M.Write32(pts + (i * 4), (uint)((int)M.Read32(pts + (i * 4)) + dx));
            M.Write32(pts + (i * 4) + 4, (uint)((int)M.Read32(pts + (i * 4) + 4) + dy));
        }

        E.LastError = 0;
        return (dx & 0xFFFF) | (dy << 16);
    }

    /// <summary>Moves and resizes a window.</summary>
    [Export]
    public static bool MoveWindow(uint hwnd, int x, int y, int width, int height, bool repaint) => Win(hwnd) is { } w ? SetWindowPosCore(w, 0, x, y, width, height, SWP_NOZORDER | SWP_NOACTIVATE | (repaint ? 0 : SWP_NOREDRAW)) : FailB(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>Converts a point from screen to client coordinates.</summary>
    [Export]
    public static bool ScreenToClient(uint hwnd, uint pt)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return hwnd == DesktopHandle;
        }

        var (x, y) = ClientOrigin(w);
        M.Write32(pt, (uint)((int)M.Read32(pt) - x));
        M.Write32(pt + 4, (uint)((int)M.Read32(pt + 4) - y));
        return true;
    }

    /// <summary>Sets the show state and normal position of a window.</summary>
    [Export]
    public static bool SetWindowPlacement(uint hwnd, uint p)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        var r = Gdi32.ReadRect(p + 28);
        SetWindowPosCore(w, 0, r.Left, r.Top, r.Width, r.Height, SWP_NOZORDER | SWP_NOACTIVATE);
        ShowWindowCore(w, (int)M.Read32(p + 8));
        return true;
    }

    /// <summary>Changes position, size, z-order and visibility of a window.</summary>
    [Export]
    public static bool SetWindowPos(uint hwnd, uint after, int x, int y, int cx, int cy, uint flags) => Win(hwnd) is { } w ? SetWindowPosCore(w, after, x, y, cx, cy, flags) : FailB(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>Shows, hides, minimizes or maximizes a window. Returns whether it was visible before.</summary>
    [Export]
    public static bool ShowWindow(uint hwnd, int cmd) => Win(hwnd) is { } w && ShowWindowCore(w, cmd);

    /// <summary>Like ShowWindow (there is only one thread).</summary>
    [Export]
    public static bool ShowWindowAsync(uint hwnd, int cmd) => Win(hwnd) is { } w && ShowWindowCore(w, cmd);
}
