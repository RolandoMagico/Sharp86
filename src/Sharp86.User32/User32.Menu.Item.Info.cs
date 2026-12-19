using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>user32.dll: menu item information (MENUITEMINFO), state and text.</content>
public static partial class User32
{
    /// <summary>Returns information about a menu item (type, state, ID, submenu, text).</summary>
    [Export]
    public static bool GetMenuItemInfoA(uint menu, uint item, bool byPosition, uint mii)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, byPosition ? MF_BYPOSITION : 0) : null;
        if (at == null)
        {
            return FailB(1456); // ERROR_MENU_ITEM_NOT_FOUND
        }

        var it = at.Value.Menu.Items[at.Value.Index];
        uint mask = M.Read32(mii + 4);

        // MENUITEMINFO: cbSize, fMask, fType, fState, wID, hSubMenu, hbmpChecked, hbmpUnchecked, dwItemData, dwTypeData, cch, hbmpItem
        if ((mask & 0x110) != 0)
        {
            M.Write32(mii + 8, it.Flags & (MF_SEPARATOR | 0x4 | 0x100 | 0x200 | 0x4000));
        }

        if ((mask & 0x1) != 0)
        {
            M.Write32(mii + 12, it.Flags & (MF_GRAYED | MF_DISABLED | MF_CHECKED | 0x1000));
        }

        if ((mask & 0x2) != 0)
        {
            M.Write32(mii + 16, it.Sub == null ? it.Id : 0);
        }

        if ((mask & 0x4) != 0)
        {
            M.Write32(mii + 20, it.Sub?.Handle ?? 0);
        }

        if ((mask & 0x50) != 0)
        {
            uint buf = M.Read32(mii + 36), cch = M.Read32(mii + 40);
            if (buf != 0 && cch > 0)
            {
                WriteText(buf, it.Text, cch, false);
            }

            M.Write32(mii + 40, (uint)it.Text.Length);
        }

        return true;
    }

    /// <summary>Returns information about a menu item (type, state, ID, submenu, text).</summary>
    [Export]
    public static bool GetMenuItemInfoW(uint menu, uint item, bool byPosition, uint mii)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, byPosition ? MF_BYPOSITION : 0) : null;
        if (at == null)
        {
            return FailB(1456); // ERROR_MENU_ITEM_NOT_FOUND
        }

        var it = at.Value.Menu.Items[at.Value.Index];
        uint mask = M.Read32(mii + 4);

        // MENUITEMINFO: cbSize, fMask, fType, fState, wID, hSubMenu, hbmpChecked, hbmpUnchecked, dwItemData, dwTypeData, cch, hbmpItem
        if ((mask & 0x110) != 0)
        {
            M.Write32(mii + 8, it.Flags & (MF_SEPARATOR | 0x4 | 0x100 | 0x200 | 0x4000));
        }

        if ((mask & 0x1) != 0)
        {
            M.Write32(mii + 12, it.Flags & (MF_GRAYED | MF_DISABLED | MF_CHECKED | 0x1000));
        }

        if ((mask & 0x2) != 0)
        {
            M.Write32(mii + 16, it.Sub == null ? it.Id : 0);
        }

        if ((mask & 0x4) != 0)
        {
            M.Write32(mii + 20, it.Sub?.Handle ?? 0);
        }

        if ((mask & 0x50) != 0)
        {
            uint buf = M.Read32(mii + 36), cch = M.Read32(mii + 40);
            if (buf != 0 && cch > 0)
            {
                WriteText(buf, it.Text, cch, true);
            }

            M.Write32(mii + 40, (uint)it.Text.Length);
        }

        return true;
    }

    /// <summary>Returns the flags of a menu item.</summary>
    [Export]
    public static uint GetMenuState(uint menu, uint item, uint flags)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, flags) : null;
        if (at == null)
        {
            return 0xFFFFFFFF;
        }

        var it = at.Value.Menu.Items[at.Value.Index];
        return it.Sub != null ? (uint)(it.Sub.Items.Count << 8) | (it.Flags & 0xFF) | MF_POPUP : it.Flags & 0xFFFF;
    }

    /// <summary>Copies the text of a menu item.</summary>
    [Export]
    public static int GetMenuStringA(uint menu, uint item, uint buf, int max, uint flags)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, flags) : null;
        if (at == null)
        {
            return 0;
        }

        string t = at.Value.Menu.Items[at.Value.Index].Text;
        return buf == 0 ? t.Length : WriteText(buf, t, (uint)Math.Max(0, max), false);
    }

    /// <summary>Copies the text of a menu item.</summary>
    [Export]
    public static int GetMenuStringW(uint menu, uint item, uint buf, int max, uint flags)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, flags) : null;
        if (at == null)
        {
            return 0;
        }

        string t = at.Value.Menu.Items[at.Value.Index].Text;
        return buf == 0 ? t.Length : WriteText(buf, t, (uint)Math.Max(0, max), true);
    }

    /// <summary>Inserts a menu item described by a MENUITEMINFO.</summary>
    [Export]
    public static bool InsertMenuItemA(uint menu, uint item, bool byPosition, uint mii)
    {
        var m = Menu(menu);
        if (m == null)
        {
            return FailB(1401);
        }

        uint mask = M.Read32(mii + 4);
        var it = new MenuItem
        {
            Flags = ((mask & 0x110) != 0 ? M.Read32(mii + 8) : 0) | ((mask & 0x1) != 0 ? M.Read32(mii + 12) : 0),
            Id = (mask & 0x2) != 0 ? M.Read32(mii + 16) : 0,
            Sub = (mask & 0x4) != 0 ? Menu(M.Read32(mii + 20)) : null,
        };
        if (it.Sub != null)
        {
            it.Flags |= MF_POPUP;
        }

        if ((mask & 0x50) != 0 && (it.Flags & MF_SEPARATOR) == 0)
        {
            it.Text = ReadText(M.Read32(mii + 36), false);
        }

        var at = FindItem(m, item, byPosition ? MF_BYPOSITION : 0);
        if (at == null)
        {
            m.Items.Add(it);
        }
        else
        {
            at.Value.Menu.Items.Insert(at.Value.Index, it);
        }

        return true;
    }

    /// <summary>Inserts a menu item described by a MENUITEMINFO.</summary>
    [Export]
    public static bool InsertMenuItemW(uint menu, uint item, bool byPosition, uint mii)
    {
        var m = Menu(menu);
        if (m == null)
        {
            return FailB(1401);
        }

        uint mask = M.Read32(mii + 4);
        var it = new MenuItem
        {
            Flags = ((mask & 0x110) != 0 ? M.Read32(mii + 8) : 0) | ((mask & 0x1) != 0 ? M.Read32(mii + 12) : 0),
            Id = (mask & 0x2) != 0 ? M.Read32(mii + 16) : 0,
            Sub = (mask & 0x4) != 0 ? Menu(M.Read32(mii + 20)) : null,
        };
        if (it.Sub != null)
        {
            it.Flags |= MF_POPUP;
        }

        if ((mask & 0x50) != 0 && (it.Flags & MF_SEPARATOR) == 0)
        {
            it.Text = ReadText(M.Read32(mii + 36), true);
        }

        var at = FindItem(m, item, byPosition ? MF_BYPOSITION : 0);
        if (at == null)
        {
            m.Items.Add(it);
        }
        else
        {
            at.Value.Menu.Items.Insert(at.Value.Index, it);
        }

        return true;
    }

    /// <summary>Changes a menu item (type, state, ID, submenu, text).</summary>
    [Export]
    public static bool SetMenuItemInfoA(uint menu, uint item, bool byPosition, uint mii)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, byPosition ? MF_BYPOSITION : 0) : null;
        if (at == null)
        {
            return FailB(1456);
        }

        var it = at.Value.Menu.Items[at.Value.Index];
        uint mask = M.Read32(mii + 4);
        if ((mask & 0x110) != 0)
        {
            it.Flags = (it.Flags & ~(MF_SEPARATOR | 0x4 | 0x100)) | (M.Read32(mii + 8) & (MF_SEPARATOR | 0x4 | 0x100));
        }

        if ((mask & 0x1) != 0)
        {
            it.Flags = (it.Flags & ~(MF_GRAYED | MF_DISABLED | MF_CHECKED)) | (M.Read32(mii + 12) & (MF_GRAYED | MF_DISABLED | MF_CHECKED));
        }

        if ((mask & 0x2) != 0)
        {
            it.Id = M.Read32(mii + 16);
        }

        if ((mask & 0x4) != 0)
        {
            it.Sub = Menu(M.Read32(mii + 20));
            if (it.Sub != null)
            {
                it.Flags |= MF_POPUP;
            }
        }

        if ((mask & 0x50) != 0 && (it.Flags & MF_SEPARATOR) == 0)
        {
            it.Text = ReadText(M.Read32(mii + 36), false);
        }

        return true;
    }

    /// <summary>Changes a menu item (type, state, ID, submenu, text).</summary>
    [Export]
    public static bool SetMenuItemInfoW(uint menu, uint item, bool byPosition, uint mii)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, byPosition ? MF_BYPOSITION : 0) : null;
        if (at == null)
        {
            return FailB(1456);
        }

        var it = at.Value.Menu.Items[at.Value.Index];
        uint mask = M.Read32(mii + 4);
        if ((mask & 0x110) != 0)
        {
            it.Flags = (it.Flags & ~(MF_SEPARATOR | 0x4 | 0x100)) | (M.Read32(mii + 8) & (MF_SEPARATOR | 0x4 | 0x100));
        }

        if ((mask & 0x1) != 0)
        {
            it.Flags = (it.Flags & ~(MF_GRAYED | MF_DISABLED | MF_CHECKED)) | (M.Read32(mii + 12) & (MF_GRAYED | MF_DISABLED | MF_CHECKED));
        }

        if ((mask & 0x2) != 0)
        {
            it.Id = M.Read32(mii + 16);
        }

        if ((mask & 0x4) != 0)
        {
            it.Sub = Menu(M.Read32(mii + 20));
            if (it.Sub != null)
            {
                it.Flags |= MF_POPUP;
            }
        }

        if ((mask & 0x50) != 0 && (it.Flags & MF_SEPARATOR) == 0)
        {
            it.Text = ReadText(M.Read32(mii + 36), true);
        }

        return true;
    }
}
