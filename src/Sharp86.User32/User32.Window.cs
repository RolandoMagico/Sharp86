using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>user32.dll: finding and enumerating windows, parents and relations.</summary>
public static partial class User32
{
    public static Window TopLevelOf(Window w)
    {
        while (w.IsChildWindow)
        {
            w = w.Parent!;
        }

        return w;
    }

    public static IEnumerable<Window> Siblings(Window w) => w.IsChildWindow ? w.Parent!.Children : Ui.TopLevel;

    /// <summary>All windows, parents before children, in z-order.</summary>
    public static IEnumerable<Window> AllWindows()
    {
        foreach (var t in Ui.TopLevel.ToArray())
        {
            foreach (var w in Tree(t))
            {
                yield return w;
            }
        }
    }

    public static IEnumerable<Window> Tree(Window w)
    {
        yield return w;
        foreach (var c in w.Children.ToArray())
        {
            foreach (var d in Tree(c))
            {
                yield return d;
            }
        }
    }

    /// <summary>True if the window and all its parents are visible.</summary>
    public static bool ReallyVisible(Window w)
    {
        for (Window? p = w; p != null; p = p.IsChildWindow ? p.Parent : null)
        {
            if (!p.Visible)
            {
                return false;
            }
        }

        return true;
    }

    // ------------------------------------------------------------------ helpers for enumeration and search

    public static IEnumerable<Window> ChildrenOf(uint hwnd) =>
        hwnd == 0 || hwnd == DesktopHandle ? Ui.TopLevel.ToArray() : Win(hwnd)?.Children.ToArray() ?? [];

    public static Window? FindWindowCore(uint parent, uint after, uint cls, uint title, bool wide)
    {
        var list = ChildrenOf(parent).ToList();
        int start = 0;
        if (after != 0)
        {
            int i = list.FindIndex(w => w.Handle == after);
            start = i < 0 ? list.Count : i + 1;
        }

        var c = cls != 0 ? FindClass(cls, wide) : null;
        if (cls != 0 && c == null)
        {
            return null;
        }

        string? t = title != 0 ? ReadText(title, wide) : null;
        for (int i = start; i < list.Count; i++)
        {
            var w = list[i];
            if (c != null && w.Class != c)
            {
                continue;
            }

            if (t != null && !string.Equals(w.Text, t, StringComparison.Ordinal))
            {
                continue;
            }

            return w;
        }

        return null;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Returns the child window at a client position (or the window itself).</summary>
    [Export]
    public static uint ChildWindowFromPoint(uint hwnd, int x, int y)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return 0;
        }

        if (x < 0 || y < 0 || x >= w.ClientWidth || y >= w.ClientHeight)
        {
            return 0;
        }

        foreach (var c in w.Children)
        {
            if (x >= c.X && y >= c.Y && x < c.X + c.Width && y < c.Y + c.Height)
            {
                return c.Handle;
            }
        }

        return hwnd;
    }

    /// <summary>Returns the child window at a client position.</summary>
    [Export]
    public static uint ChildWindowFromPointEx(uint hwnd, int x, int y, uint flags) => ChildWindowFromPoint(hwnd, x, y);

    /// <summary>Calls a callback for every child window (recursively).</summary>
    [Export]
    public static bool EnumChildWindows(uint parent, uint proc, uint lParam)
    {
        var p = Win(parent);
        var list = p != null ? Tree(p).Skip(1).ToArray() : AllWindows().Where(w => w.IsChildWindow).ToArray();
        foreach (var w in list)
        {
            if (!w.Destroyed && E.CallGuest(proc, w.Handle, lParam) == 0)
            {
                break;
            }
        }

        return true;
    }

    /// <summary>Calls a callback for every top-level window of a thread (there is only one thread).</summary>
    [Export]
    public static bool EnumThreadWindows(uint threadId, uint proc, uint lParam)
    {
        foreach (var w in Ui.TopLevel.ToArray())
        {
            if (!w.Destroyed && E.CallGuest(proc, w.Handle, lParam) == 0)
            {
                break;
            }
        }

        return true;
    }

    /// <summary>Calls a callback for every top-level window.</summary>
    [Export]
    public static bool EnumWindows(uint proc, uint lParam)
    {
        foreach (var w in Ui.TopLevel.ToArray())
        {
            if (!w.Destroyed && E.CallGuest(proc, w.Handle, lParam) == 0)
            {
                break;
            }
        }

        return true;
    }

    /// <summary>Finds a top-level window by class name and/or title.</summary>
    [Export]
    public static uint FindWindowA(uint className, uint title) => FindWindowCore(0, 0, className, title, false)?.Handle ?? 0;

    /// <summary>Finds a child (or top-level) window by class name and/or title, after a given window.</summary>
    [Export]
    public static uint FindWindowExA(uint parent, uint after, uint className, uint title) => FindWindowCore(parent, after, className, title, false)?.Handle ?? 0;

    /// <summary>Finds a child (or top-level) window by class name and/or title, after a given window.</summary>
    [Export]
    public static uint FindWindowExW(uint parent, uint after, uint className, uint title) => FindWindowCore(parent, after, className, title, true)?.Handle ?? 0;

    /// <summary>Finds a top-level window by class name and/or title.</summary>
    [Export]
    public static uint FindWindowW(uint className, uint title) => FindWindowCore(0, 0, className, title, true)?.Handle ?? 0;

    /// <summary>Returns the parent, root or root owner of a window.</summary>
    [Export]
    public static uint GetAncestor(uint hwnd, uint flags)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return 0;
        }

        switch (flags)
        {
            case 1: return w.IsChildWindow ? w.Parent!.Handle : DesktopHandle;   // GA_PARENT
            case 2: return TopLevelOf(w).Handle;                                  // GA_ROOT
            default:                                                              // GA_ROOTOWNER
                var t = TopLevelOf(w);
                while (Win(t.Owner) is { } o)
                {
                    t = TopLevelOf(o);
                }

                return t.Handle;
        }
    }

    [Export]
    public static uint GetDesktopWindow() => 0x10010;

    /// <summary>Returns the parent of a child window, or the owner of a popup window.</summary>
    [Export]
    public static uint GetParent(uint hwnd)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return Fail(ERROR_INVALID_WINDOW_HANDLE);
        }

        if (w.IsChildWindow)
        {
            return w.Parent!.Handle;
        }

        return (w.Style & WS_POPUP) != 0 ? w.Owner : 0;
    }

    /// <summary>Returns the topmost child of a window (or the topmost top-level window).</summary>
    [Export]
    public static uint GetTopWindow(uint hwnd) => ChildrenOf(hwnd).FirstOrDefault()?.Handle ?? 0;

    /// <summary>Returns a related window (sibling, owner or first child) in z-order.</summary>
    [Export]
    public static uint GetWindow(uint hwnd, uint cmd)
    {
        if (hwnd == DesktopHandle)
        {
            return cmd == 5 ? Ui.TopLevel.FirstOrDefault()?.Handle ?? 0 : 0;
        }

        var w = Win(hwnd);
        if (w == null)
        {
            return Fail(ERROR_INVALID_WINDOW_HANDLE);
        }

        var sib = Siblings(w).ToList();
        int i = sib.IndexOf(w);
        return cmd switch
        {
            0 => sib.FirstOrDefault()?.Handle ?? 0,                        // GW_HWNDFIRST
            1 => sib.LastOrDefault()?.Handle ?? 0,                         // GW_HWNDLAST
            2 => i + 1 < sib.Count ? sib[i + 1].Handle : 0,                // GW_HWNDNEXT
            3 => i > 0 ? sib[i - 1].Handle : 0,                            // GW_HWNDPREV
            4 => w.IsChildWindow ? 0 : w.Owner,                            // GW_OWNER
            5 => w.Children.FirstOrDefault()?.Handle ?? 0,                 // GW_CHILD
            6 => Ui.TopLevel.FirstOrDefault(t => t.Owner == hwnd && t.Visible)?.Handle ?? 0, // GW_ENABLEDPOPUP
            _ => 0,
        };
    }

    /// <summary>Returns the thread (and process) that created a window.</summary>
    [Export]
    public static uint GetWindowThreadProcessId(uint hwnd, uint pProcessId)
    {
        if (Win(hwnd) == null && hwnd != DesktopHandle)
        {
            return Fail(ERROR_INVALID_WINDOW_HANDLE);
        }

        if (pProcessId != 0)
        {
            M.Write32(pProcessId, E.ProcessId);
        }

        return E.ThreadId;
    }

    /// <summary>Checks whether a window is a (direct or indirect) child of another.</summary>
    [Export]
    public static bool IsChild(uint parent, uint hwnd) => Win(hwnd) is { } w && w.IsChildWindow && Tree(Win(parent) ?? w).Contains(w) && parent != hwnd;

    /// <summary>Checks whether a window stopped responding.</summary>
    [Export]
    public static bool IsHungAppWindow(uint hwnd) => false;

    /// <summary>Checks whether a handle is an existing window.</summary>
    [Export]
    public static bool IsWindow(uint hwnd) => Win(hwnd) != null || hwnd == DesktopHandle;

    /// <summary>Checks whether a window procedure expects UTF-16 text.</summary>
    [Export]
    public static bool IsWindowUnicode(uint hwnd) => Win(hwnd) is { } w && w.Wide;

    /// <summary>Checks whether a window and all its parents have WS_VISIBLE.</summary>
    [Export]
    public static bool IsWindowVisible(uint hwnd) => hwnd == DesktopHandle || (Win(hwnd) is { } w && ReallyVisible(w));

    /// <summary>Moves a window to another parent (or makes it top-level).</summary>
    [Export]
    public static uint SetParent(uint hwnd, uint newParent)
    {
        var w = Win(hwnd);
        if (w == null)
        {
            return Fail(ERROR_INVALID_WINDOW_HANDLE);
        }

        var np = newParent == 0 || newParent == DesktopHandle ? null : Win(newParent);
        if (newParent != 0 && newParent != DesktopHandle && np == null)
        {
            return Fail(ERROR_INVALID_WINDOW_HANDLE);
        }

        uint old = w.IsChildWindow ? w.Parent!.Handle : DesktopHandle;
        if (w.IsChildWindow)
        {
            w.Parent!.Children.Remove(w);
        }
        else
        {
            Ui.TopLevel.Remove(w);
        }

        w.Parent = np;

        // as on Windows, the window goes to the top of the new parent's z-order
        if (np != null)
        {
            np.Children.Insert(0, w);
            w.Style |= WS_CHILD;
        }
        else
        {
            Ui.TopLevel.Insert(0, w);
            w.Style &= ~WS_CHILD;
        }

        Invalidate(w, null, true);
        return old;
    }

    /// <summary>
    /// Returns the window at a screen position, with Windows' hit testing: group boxes and plain static controls
    /// (HTTRANSPARENT) let the point through to the controls below them.
    /// </summary>
    [Export]
    public static uint WindowFromPoint(int x, int y) => HitTest(x, y, capture: false)?.Handle ?? 0;
}
