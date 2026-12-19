using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: menus.</content>
public static partial class User32
{
    public const uint MF_BYCOMMAND = 0;
    public const uint MF_BYPOSITION = 0x400;
    public const uint MF_SEPARATOR = 0x800;
    public const uint MF_GRAYED = 0x1;
    public const uint MF_DISABLED = 0x2;
    public const uint MF_CHECKED = 0x8;
    public const uint MF_POPUP = 0x10;
    public const uint MF_STRING = 0;
    public const uint MF_END = 0x80;
    public const uint MF_OWNERDRAW = 0x100;
    public const uint MF_BITMAP = 0x4;

    public static MenuObject? Menu(uint h) => E.Handles.Get(h) as MenuObject;

    public static MenuObject NewMenu(bool popup)
    {
        var m = new MenuObject { Popup = popup };
        m.Handle = E.Handles.Add(m);
        return m;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Checks one item of a range and unchecks the others.</summary>
    [Export]
    public static bool CheckMenuRadioItem(uint menu, uint first, uint last, uint check, uint flags)
    {
        var m = Menu(menu);
        if (m == null)
        {
            return false;
        }

        for (uint i = first; i <= last; i++)
        {
            if (FindItem(m, i, flags) is { } at)
            {
                var it = at.Menu.Items[at.Index];
                it.Flags = i == check ? it.Flags | MF_CHECKED : it.Flags & ~MF_CHECKED;
            }
        }

        return true;
    }

    /// <summary>Creates an empty menu bar.</summary>
    [Export]
    public static uint CreateMenu() => NewMenu(false).Handle;

    /// <summary>Creates an empty popup menu.</summary>
    [Export]
    public static uint CreatePopupMenu() => NewMenu(true).Handle;

    /// <summary>Destroys a menu.</summary>
    [Export]
    public static bool DestroyMenu(uint menu) => Menu(menu) != null && E.Handles.Close(menu);

    /// <summary>Redraws the menu bar.</summary>
    [Export]
    public static bool DrawMenuBar(uint hwnd) => Win(hwnd) != null;

    /// <summary>Closes the active menu.</summary>
    [Export]
    public static bool EndMenu() => true;

    /// <summary>Returns the menu bar of a window.</summary>
    [Export]
    public static uint GetMenu(uint hwnd) => Win(hwnd) is { IsChildWindow: false } w ? w.Menu : 0;

    /// <summary>Returns the size of the menu check-mark bitmap.</summary>
    [Export]
    public static int GetMenuCheckMarkDimensions() => (13 << 16) | 13;

    /// <summary>Returns the default item of a menu (none).</summary>
    [Export]
    public static uint GetMenuDefaultItem(uint menu, uint byPosition, uint flags) => 0xFFFFFFFF;

    /// <summary>Returns the submenu at a position.</summary>
    [Export]
    public static uint GetSubMenu(uint menu, int position) => Menu(menu) is { } m && position >= 0 && position < m.Items.Count ? m.Items[position].Sub?.Handle ?? 0 : 0;

    /// <summary>Returns the window menu (system menu) of a window.</summary>
    [Export]
    public static uint GetSystemMenu(uint hwnd, bool revert)
    {
        var w = Win(hwnd);
        if (w == null || revert)
        {
            return 0;
        }

        if (w.Props.TryGetValue("sharp86.sysmenu", out uint h))
        {
            return h;
        }

        var m = NewMenu(true);
        foreach (var (id, text) in new[] { (0xF120u, "&Restore"), (0xF010u, "&Move"), (0xF000u, "&Size"), (0xF020u, "Mi&nimize"), (0xF030u, "Ma&ximize"), (0u, string.Empty), (0xF060u, "&Close\tAlt+F4") })
            m.Items.Add(new MenuItem { Id = id, Text = text, Flags = id == 0 ? MF_SEPARATOR : 0 });
        w.Props["sharp86.sysmenu"] = m.Handle;
        return m.Handle;
    }

    /// <summary>Highlights a menu bar item.</summary>
    [Export]
    public static bool HiliteMenuItem(uint hwnd, uint menu, uint item, uint flags) => true;

    /// <summary>Checks whether a handle is a menu.</summary>
    [Export]
    public static bool IsMenu(uint menu) => Menu(menu) != null;

    /// <summary>Assigns a menu bar to a window (the client area shrinks by the menu height).</summary>
    [Export]
    public static bool SetMenu(uint hwnd, uint menu)
    {
        var w = Win(hwnd);
        if (w == null || w.IsChildWindow)
        {
            return FailB(ERROR_INVALID_WINDOW_HANDLE);
        }

        w.Menu = menu;
        EnsureSurface(w);
        Send(w, WM_SIZE, 0, (uint)(w.ClientWidth & 0xFFFF) | ((uint)w.ClientHeight << 16));
        return true;
    }

    /// <summary>Sets the default item of a menu (drawn bold on Windows).</summary>
    [Export]
    public static bool SetMenuDefaultItem(uint menu, uint item, uint byPosition) => Menu(menu) != null;

    /// <summary>Shows a context menu and waits for a choice (no input headless: nothing is chosen).</summary>
    [Export]
    public static int TrackPopupMenu(uint menu, uint flags, int x, int y, int reserved, uint hwnd, uint rect) => 0;

    /// <summary>Shows a context menu and waits for a choice (no input headless: nothing is chosen).</summary>
    [Export]
    public static int TrackPopupMenuEx(uint menu, uint flags, int x, int y, uint hwnd, uint parms) => 0;

    public sealed class MenuItem
    {
        public uint Flags;
        public uint Id;
        public string Text = string.Empty;
        public MenuObject? Sub;

        public bool Separator => (this.Flags & MF_SEPARATOR) != 0;
    }

    public sealed class MenuObject
    {
        public readonly List<MenuItem> Items = [];

        public uint Handle;

        public bool Popup;
    }
}
