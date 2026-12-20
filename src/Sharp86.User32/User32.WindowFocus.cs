using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: activation, focus and capture.</content>
public static partial class User32
{
    public static void Activate(Window w)
    {
        var ui = Ui;
        w = TopLevelOf(w);
        if (ui.Active == w.Handle)
        {
            return;
        }

        uint old = ui.Active;
        if (HasHooks(WH_CBT))
        {
            uint act = E.ProcessHeap.Alloc(8); // CBTACTIVATESTRUCT: fMouse, hWndActive
            M.Write32(act, 0);
            M.Write32(act + 4, old);
            bool veto = CallHooks(WH_CBT, HCBT_ACTIVATE, w.Handle, act) != 0;
            E.ProcessHeap.Free(act);
            if (veto || w.Destroyed)
            {
                return;
            }
        }

        if (Win(old) is { } o)
        {
            Send(o, WM_NCACTIVATE, 0, 0);
            Send(o, WM_ACTIVATE, 0, w.Handle);
        }

        ui.Active = w.Handle;
        ui.TopLevel.Remove(w);
        ui.TopLevel.Insert(0, w);
        if (old == 0)
        {
            Send(w, WM_ACTIVATEAPP, 1, 0);
        }

        Send(w, WM_NCACTIVATE, 1, 0);
        Send(w, WM_ACTIVATE, 1, old);
    }

    public static uint SetFocusCore(uint hwnd)
    {
        var ui = Ui;
        uint old = ui.Focus;
        if (old == hwnd)
        {
            return old;
        }

        if (CbtVetoes(HCBT_SETFOCUS, hwnd, old))
        {
            return old;
        }

        if (hwnd != 0 && Win(hwnd) is { } nw)
        {
            Activate(nw);
        }

        if (Win(old) is { } ow)
        {
            Send(ow, WM_KILLFOCUS, hwnd, 0);
        }

        ui.Focus = hwnd;
        if (Win(hwnd) is { } w)
        {
            Send(w, WM_SETFOCUS, old, 0);
        }

        return old;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Enables or disables a window (WM_ENABLE). Returns whether it was disabled before.</summary>
    [Export]
    public static bool EnableWindow(uint hwnd, bool enable)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return false;
        }

        bool wasDisabled = (w.Style & WS_DISABLED) != 0;
        if (wasDisabled == enable)
        {
            if (enable)
            {
                w.Style &= ~WS_DISABLED;
            }
            else
            {
                w.Style |= WS_DISABLED;
            }

            Send(w, WM_ENABLE, enable ? 1u : 0u, 0);
            Invalidate(w, null, true);
        }

        return wasDisabled;
    }

    /// <summary>Flashes a window's caption (no visible effect headless).</summary>
    [Export]
    public static bool FlashWindow(uint hwnd, bool invert) => false;

    /// <summary>Flashes a window's caption or taskbar button (no visible effect headless).</summary>
    [Export]
    public static bool FlashWindowEx(uint info) => false;

    /// <summary>Returns the active top-level window.</summary>
    [Export]
    public static uint GetActiveWindow() => Ui.Active;

    /// <summary>Returns the window that captured the mouse.</summary>
    [Export]
    public static uint GetCapture() => Ui.Capture;

    /// <summary>Returns the window with the keyboard focus.</summary>
    [Export]
    public static uint GetFocus() => Ui.Focus;

    /// <summary>Returns the foreground window (the active window of this process).</summary>
    [Export]
    public static uint GetForegroundWindow() => Ui.Active;

    /// <summary>Returns the active, focus and capture windows.</summary>
    [Export]
    public static bool GetGUIThreadInfo(uint thread, uint info)
    {
        // GUITHREADINFO: cbSize, flags, hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret, rcCaret
        M.Write32(info + 8, Ui.Active);
        M.Write32(info + 12, Ui.Focus);
        M.Write32(info + 16, Ui.Capture);
        return true;
    }

    /// <summary>Returns the most recently active popup owned by a window (the window itself).</summary>
    [Export]
    public static uint GetLastActivePopup(uint hwnd) => hwnd;

    /// <summary>Checks whether a window accepts input.</summary>
    [Export]
    public static bool IsWindowEnabled(uint hwnd) => Win(hwnd) is { } w && (w.Style & WS_DISABLED) == 0;

    /// <summary>Releases the mouse capture; the capture window gets WM_CAPTURECHANGED.</summary>
    [Export]
    public static bool ReleaseCapture()
    {
        uint old = Ui.Capture;
        Ui.Capture = 0;
        if (old != 0 && Win(old) is { } w)
        {
            Send(w, WM_CAPTURECHANGED, 0, 0);
        }

        if (old != 0)
        {
            QueueMouseMove();
        }

        return true;
    }

    /// <summary>Activates a top-level window.</summary>
    [Export]
    public static uint SetActiveWindow(uint hwnd)
    {
        uint old = Ui.Active;
        if (Win(hwnd) is { } w)
        {
            Activate(w);
        }

        return old;
    }

    /// <summary>Captures the mouse for a window; the previous capture window gets WM_CAPTURECHANGED.</summary>
    [Export]
    public static uint SetCapture(uint hwnd)
    {
        uint old = Ui.Capture;
        Ui.Capture = hwnd;

        // the window that loses the capture is told (MFC controls reset their "pressed" state here)
        if (old != 0 && old != hwnd && Win(old) is { } w)
        {
            Send(w, WM_CAPTURECHANGED, 0, hwnd);
        }

        if (old != hwnd)
        {
            QueueMouseMove();
        }

        return old;
    }

    /// <summary>Gives the keyboard focus to a window (WM_KILLFOCUS/WM_SETFOCUS).</summary>
    [Export]
    public static uint SetFocus(uint hwnd) => hwnd == 0 || Win(hwnd) != null ? SetFocusCore(hwnd) : Fail(ERROR_INVALID_WINDOW_HANDLE);

    /// <summary>Brings a window to the foreground and activates it.</summary>
    [Export]
    public static bool SetForegroundWindow(uint hwnd)
    {
        if (Win(hwnd) is not { } w)
        {
            return false;
        }

        Activate(w);
        return true;
    }
}
