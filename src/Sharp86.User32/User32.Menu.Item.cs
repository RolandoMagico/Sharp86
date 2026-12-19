using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>user32.dll: inserting, querying and changing menu items.</summary>
public static partial class User32
{
    /// <summary>Finds an item by command ID (searching submenus) or by position.</summary>
    public static (MenuObject menu, int index)? FindItem(MenuObject m, uint item, uint flags)
    {
        if ((flags & MF_BYPOSITION) != 0) return item < m.Items.Count ? (m, (int)item) : null;
        for (int i = 0; i < m.Items.Count; i++)
        {
            var it = m.Items[i];
            if (it.Sub == null && it.Id == item) return (m, i);
            if (it.Sub != null)
            {
                if (it.Id == item) return (m, i);
                var r = FindItem(it.Sub, item, flags);
                if (r != null) return r;
            }
        }
        return null;
    }

    /// <summary>Builds a menu item from AppendMenu/InsertMenu/ModifyMenu arguments.</summary>
    public static MenuItem MakeItem(uint flags, uint idOrPopup, uint newItem, bool wide)
    {
        var it = new MenuItem { Flags = flags };
        if ((flags & MF_POPUP) != 0)
        {
            it.Sub = Menu(idOrPopup);
            it.Id = idOrPopup;
        }
        else it.Id = idOrPopup;
        if ((flags & (MF_SEPARATOR | MF_BITMAP | MF_OWNERDRAW)) == 0) it.Text = ReadText(newItem, wide);
        return it;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Adds an item, separator or submenu at the end of a menu.</summary>
    [Export]
    public static bool AppendMenuA(uint menu, uint flags, uint id, uint item)
    {
        var m = Menu(menu);
        if (m == null) return FailB(1401); // ERROR_INVALID_MENU_HANDLE
        m.Items.Add(MakeItem(flags, id, item, false));
        return true;
    }

    /// <summary>Adds an item, separator or submenu at the end of a menu.</summary>
    [Export]
    public static bool AppendMenuW(uint menu, uint flags, uint id, uint item)
    {
        var m = Menu(menu);
        if (m == null) return FailB(1401); // ERROR_INVALID_MENU_HANDLE
        m.Items.Add(MakeItem(flags, id, item, true));
        return true;
    }

    /// <summary>Sets or clears the check mark of a menu item.</summary>
    [Export]
    public static uint CheckMenuItem(uint menu, uint item, uint flags)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, flags) : null;
        if (at == null) return 0xFFFFFFFF;
        var it = at.Value.menu.Items[at.Value.index];
        uint old = it.Flags & MF_CHECKED;
        it.Flags = (it.Flags & ~MF_CHECKED) | (flags & MF_CHECKED);
        return old;
    }

    /// <summary>Removes a menu item and destroys its submenu.</summary>
    [Export]
    public static bool DeleteMenu(uint menu, uint position, uint flags)
    {
        var m = Menu(menu);
        var at = m == null ? null : FindItem(m, position, flags);
        if (at == null) return false;
        var it = at.Value.menu.Items[at.Value.index];
        at.Value.menu.Items.RemoveAt(at.Value.index);
        if (it.Sub != null) E.Handles.Close(it.Sub.Handle);
        return true;
    }

    /// <summary>Enables, disables or grays a menu item.</summary>
    [Export]
    public static int EnableMenuItem(uint menu, uint item, uint flags)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, flags) : null;
        if (at == null) return -1;
        var it = at.Value.menu.Items[at.Value.index];
        int old = (int)(it.Flags & (MF_GRAYED | MF_DISABLED));
        it.Flags = (it.Flags & ~(MF_GRAYED | MF_DISABLED)) | (flags & (MF_GRAYED | MF_DISABLED));
        return old;
    }

    /// <summary>Returns the number of items in a menu.</summary>
    [Export]
    public static int GetMenuItemCount(uint menu) => Menu(menu)?.Items.Count ?? -1;

    /// <summary>Returns the command ID of the item at a position.</summary>
    [Export]
    public static uint GetMenuItemID(uint menu, int position) => Menu(menu) is { } m && position >= 0 && position < m.Items.Count && m.Items[position].Sub == null ? m.Items[position].Id : 0xFFFFFFFF;

    /// <summary>Returns information about a menu item (type, state, ID, submenu, text).</summary>
    [Export]
    public static bool GetMenuItemInfoA(uint menu, uint item, bool byPosition, uint mii)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, byPosition ? MF_BYPOSITION : 0) : null;
        if (at == null) return FailB(1456); // ERROR_MENU_ITEM_NOT_FOUND
        var it = at.Value.menu.Items[at.Value.index];
        uint mask = M.Read32(mii + 4);
        // MENUITEMINFO: cbSize, fMask, fType, fState, wID, hSubMenu, hbmpChecked, hbmpUnchecked, dwItemData, dwTypeData, cch, hbmpItem
        if ((mask & 0x110) != 0) M.Write32(mii + 8, it.Flags & (MF_SEPARATOR | 0x4 | 0x100 | 0x200 | 0x4000));
        if ((mask & 0x1) != 0) M.Write32(mii + 12, it.Flags & (MF_GRAYED | MF_DISABLED | MF_CHECKED | 0x1000));
        if ((mask & 0x2) != 0) M.Write32(mii + 16, it.Sub == null ? it.Id : 0);
        if ((mask & 0x4) != 0) M.Write32(mii + 20, it.Sub?.Handle ?? 0);
        if ((mask & 0x50) != 0)
        {
            uint buf = M.Read32(mii + 36), cch = M.Read32(mii + 40);
            if (buf != 0 && cch > 0) WriteText(buf, it.Text, cch, false);
            M.Write32(mii + 40, (uint)it.Text.Length);
        }
        return true;
    }

    /// <summary>Returns information about a menu item (type, state, ID, submenu, text).</summary>
    [Export]
    public static bool GetMenuItemInfoW(uint menu, uint item, bool byPosition, uint mii)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, byPosition ? MF_BYPOSITION : 0) : null;
        if (at == null) return FailB(1456); // ERROR_MENU_ITEM_NOT_FOUND
        var it = at.Value.menu.Items[at.Value.index];
        uint mask = M.Read32(mii + 4);
        // MENUITEMINFO: cbSize, fMask, fType, fState, wID, hSubMenu, hbmpChecked, hbmpUnchecked, dwItemData, dwTypeData, cch, hbmpItem
        if ((mask & 0x110) != 0) M.Write32(mii + 8, it.Flags & (MF_SEPARATOR | 0x4 | 0x100 | 0x200 | 0x4000));
        if ((mask & 0x1) != 0) M.Write32(mii + 12, it.Flags & (MF_GRAYED | MF_DISABLED | MF_CHECKED | 0x1000));
        if ((mask & 0x2) != 0) M.Write32(mii + 16, it.Sub == null ? it.Id : 0);
        if ((mask & 0x4) != 0) M.Write32(mii + 20, it.Sub?.Handle ?? 0);
        if ((mask & 0x50) != 0)
        {
            uint buf = M.Read32(mii + 36), cch = M.Read32(mii + 40);
            if (buf != 0 && cch > 0) WriteText(buf, it.Text, cch, true);
            M.Write32(mii + 40, (uint)it.Text.Length);
        }
        return true;
    }

    /// <summary>Returns the flags of a menu item.</summary>
    [Export]
    public static uint GetMenuState(uint menu, uint item, uint flags)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, flags) : null;
        if (at == null) return 0xFFFFFFFF;
        var it = at.Value.menu.Items[at.Value.index];
        return it.Sub != null ? (uint)(it.Sub.Items.Count << 8) | (it.Flags & 0xFF) | MF_POPUP : it.Flags & 0xFFFF;
    }

    /// <summary>Copies the text of a menu item.</summary>
    [Export]
    public static int GetMenuStringA(uint menu, uint item, uint buf, int max, uint flags)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, flags) : null;
        if (at == null) return 0;
        string t = at.Value.menu.Items[at.Value.index].Text;
        return buf == 0 ? t.Length : WriteText(buf, t, (uint)Math.Max(0, max), false);
    }

    /// <summary>Copies the text of a menu item.</summary>
    [Export]
    public static int GetMenuStringW(uint menu, uint item, uint buf, int max, uint flags)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, flags) : null;
        if (at == null) return 0;
        string t = at.Value.menu.Items[at.Value.index].Text;
        return buf == 0 ? t.Length : WriteText(buf, t, (uint)Math.Max(0, max), true);
    }

    /// <summary>Inserts an item before another item of a menu.</summary>
    [Export]
    public static bool InsertMenuA(uint menu, uint position, uint flags, uint id, uint item)
    {
        var m = Menu(menu);
        if (m == null) return FailB(1401);
        var it = MakeItem(flags & ~MF_BYPOSITION, id, item, false);
        if (position == 0xFFFFFFFF)
        {
            m.Items.Add(it);
            return true;
        }
        var at = FindItem(m, position, flags);
        if (at == null) m.Items.Add(it); else at.Value.menu.Items.Insert(at.Value.index, it);
        return true;
    }

    /// <summary>Inserts a menu item described by a MENUITEMINFO.</summary>
    [Export]
    public static bool InsertMenuItemA(uint menu, uint item, bool byPosition, uint mii)
    {
        var m = Menu(menu);
        if (m == null) return FailB(1401);
        uint mask = M.Read32(mii + 4);
        var it = new MenuItem
        {
            Flags = ((mask & 0x110) != 0 ? M.Read32(mii + 8) : 0) | ((mask & 0x1) != 0 ? M.Read32(mii + 12) : 0),
            Id = (mask & 0x2) != 0 ? M.Read32(mii + 16) : 0,
            Sub = (mask & 0x4) != 0 ? Menu(M.Read32(mii + 20)) : null,
        };
        if (it.Sub != null) it.Flags |= MF_POPUP;
        if ((mask & 0x50) != 0 && (it.Flags & MF_SEPARATOR) == 0) it.Text = ReadText(M.Read32(mii + 36), false);
        var at = FindItem(m, item, byPosition ? MF_BYPOSITION : 0);
        if (at == null) m.Items.Add(it); else at.Value.menu.Items.Insert(at.Value.index, it);
        return true;
    }

    /// <summary>Inserts a menu item described by a MENUITEMINFO.</summary>
    [Export]
    public static bool InsertMenuItemW(uint menu, uint item, bool byPosition, uint mii)
    {
        var m = Menu(menu);
        if (m == null) return FailB(1401);
        uint mask = M.Read32(mii + 4);
        var it = new MenuItem
        {
            Flags = ((mask & 0x110) != 0 ? M.Read32(mii + 8) : 0) | ((mask & 0x1) != 0 ? M.Read32(mii + 12) : 0),
            Id = (mask & 0x2) != 0 ? M.Read32(mii + 16) : 0,
            Sub = (mask & 0x4) != 0 ? Menu(M.Read32(mii + 20)) : null,
        };
        if (it.Sub != null) it.Flags |= MF_POPUP;
        if ((mask & 0x50) != 0 && (it.Flags & MF_SEPARATOR) == 0) it.Text = ReadText(M.Read32(mii + 36), true);
        var at = FindItem(m, item, byPosition ? MF_BYPOSITION : 0);
        if (at == null) m.Items.Add(it); else at.Value.menu.Items.Insert(at.Value.index, it);
        return true;
    }

    /// <summary>Inserts an item before another item of a menu.</summary>
    [Export]
    public static bool InsertMenuW(uint menu, uint position, uint flags, uint id, uint item)
    {
        var m = Menu(menu);
        if (m == null) return FailB(1401);
        var it = MakeItem(flags & ~MF_BYPOSITION, id, item, true);
        if (position == 0xFFFFFFFF)
        {
            m.Items.Add(it);
            return true;
        }
        var at = FindItem(m, position, flags);
        if (at == null) m.Items.Add(it); else at.Value.menu.Items.Insert(at.Value.index, it);
        return true;
    }

    /// <summary>Replaces a menu item.</summary>
    [Export]
    public static bool ModifyMenuA(uint menu, uint position, uint flags, uint id, uint item)
    {
        var m = Menu(menu);
        var at = m == null ? null : FindItem(m, position, flags);
        if (at == null) return false;
        at.Value.menu.Items[at.Value.index] = MakeItem(flags & ~MF_BYPOSITION, id, item, false);
        return true;
    }

    /// <summary>Replaces a menu item.</summary>
    [Export]
    public static bool ModifyMenuW(uint menu, uint position, uint flags, uint id, uint item)
    {
        var m = Menu(menu);
        var at = m == null ? null : FindItem(m, position, flags);
        if (at == null) return false;
        at.Value.menu.Items[at.Value.index] = MakeItem(flags & ~MF_BYPOSITION, id, item, true);
        return true;
    }

    /// <summary>Removes a menu item (a submenu is kept).</summary>
    [Export]
    public static bool RemoveMenu(uint menu, uint position, uint flags)
    {
        var m = Menu(menu);
        var at = m == null ? null : FindItem(m, position, flags);
        if (at == null) return false;
        at.Value.menu.Items.RemoveAt(at.Value.index);
        return true;
    }

    /// <summary>Sets the check-mark bitmaps of a menu item (not drawn headless).</summary>
    [Export]
    public static bool SetMenuItemBitmaps(uint menu, uint position, uint flags, uint uncheckedBitmap, uint checkedBitmap) => Menu(menu) is { } m && FindItem(m, position, flags) != null;

    /// <summary>Changes a menu item (type, state, ID, submenu, text).</summary>
    [Export]
    public static bool SetMenuItemInfoA(uint menu, uint item, bool byPosition, uint mii)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, byPosition ? MF_BYPOSITION : 0) : null;
        if (at == null) return FailB(1456);
        var it = at.Value.menu.Items[at.Value.index];
        uint mask = M.Read32(mii + 4);
        if ((mask & 0x110) != 0) it.Flags = (it.Flags & ~(MF_SEPARATOR | 0x4 | 0x100)) | (M.Read32(mii + 8) & (MF_SEPARATOR | 0x4 | 0x100));
        if ((mask & 0x1) != 0) it.Flags = (it.Flags & ~(MF_GRAYED | MF_DISABLED | MF_CHECKED)) | (M.Read32(mii + 12) & (MF_GRAYED | MF_DISABLED | MF_CHECKED));
        if ((mask & 0x2) != 0) it.Id = M.Read32(mii + 16);
        if ((mask & 0x4) != 0)
        {
            it.Sub = Menu(M.Read32(mii + 20));
            if (it.Sub != null) it.Flags |= MF_POPUP;
        }
        if ((mask & 0x50) != 0 && (it.Flags & MF_SEPARATOR) == 0) it.Text = ReadText(M.Read32(mii + 36), false);
        return true;
    }

    /// <summary>Changes a menu item (type, state, ID, submenu, text).</summary>
    [Export]
    public static bool SetMenuItemInfoW(uint menu, uint item, bool byPosition, uint mii)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, byPosition ? MF_BYPOSITION : 0) : null;
        if (at == null) return FailB(1456);
        var it = at.Value.menu.Items[at.Value.index];
        uint mask = M.Read32(mii + 4);
        if ((mask & 0x110) != 0) it.Flags = (it.Flags & ~(MF_SEPARATOR | 0x4 | 0x100)) | (M.Read32(mii + 8) & (MF_SEPARATOR | 0x4 | 0x100));
        if ((mask & 0x1) != 0) it.Flags = (it.Flags & ~(MF_GRAYED | MF_DISABLED | MF_CHECKED)) | (M.Read32(mii + 12) & (MF_GRAYED | MF_DISABLED | MF_CHECKED));
        if ((mask & 0x2) != 0) it.Id = M.Read32(mii + 16);
        if ((mask & 0x4) != 0)
        {
            it.Sub = Menu(M.Read32(mii + 20));
            if (it.Sub != null) it.Flags |= MF_POPUP;
        }
        if ((mask & 0x50) != 0 && (it.Flags & MF_SEPARATOR) == 0) it.Text = ReadText(M.Read32(mii + 36), true);
        return true;
    }
}
