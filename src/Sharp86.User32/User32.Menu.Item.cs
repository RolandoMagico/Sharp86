using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>user32.dll: inserting, querying and changing menu items.</summary>
public static partial class User32
{
    /// <summary>Finds an item by command ID (searching submenus) or by position.</summary>
    public static (MenuObject menu, int index)? FindItem(MenuObject m, uint item, uint flags)
    {
        if ((flags & MF_BYPOSITION) != 0)
        {
            return item < m.Items.Count ? (m, (int)item) : null;
        }

        for (int i = 0; i < m.Items.Count; i++)
        {
            var it = m.Items[i];
            if (it.Sub == null && it.Id == item)
            {
                return (m, i);
            }

            if (it.Sub != null)
            {
                if (it.Id == item)
                {
                    return (m, i);
                }

                var r = FindItem(it.Sub, item, flags);
                if (r != null)
                {
                    return r;
                }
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
        else
        {
            it.Id = idOrPopup;
        }

        if ((flags & (MF_SEPARATOR | MF_BITMAP | MF_OWNERDRAW)) == 0)
        {
            it.Text = ReadText(newItem, wide);
        }

        return it;
    }

    // ------------------------------------------------------------------ exported functions

    /// <summary>Adds an item, separator or submenu at the end of a menu.</summary>
    [Export]
    public static bool AppendMenuA(uint menu, uint flags, uint id, uint item)
    {
        var m = Menu(menu);
        if (m == null)
        {
            return FailB(1401); // ERROR_INVALID_MENU_HANDLE
        }

        m.Items.Add(MakeItem(flags, id, item, false));
        return true;
    }

    /// <summary>Adds an item, separator or submenu at the end of a menu.</summary>
    [Export]
    public static bool AppendMenuW(uint menu, uint flags, uint id, uint item)
    {
        var m = Menu(menu);
        if (m == null)
        {
            return FailB(1401); // ERROR_INVALID_MENU_HANDLE
        }

        m.Items.Add(MakeItem(flags, id, item, true));
        return true;
    }

    /// <summary>Sets or clears the check mark of a menu item.</summary>
    [Export]
    public static uint CheckMenuItem(uint menu, uint item, uint flags)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, flags) : null;
        if (at == null)
        {
            return 0xFFFFFFFF;
        }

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
        if (at == null)
        {
            return false;
        }

        var it = at.Value.menu.Items[at.Value.index];
        at.Value.menu.Items.RemoveAt(at.Value.index);
        if (it.Sub != null)
        {
            E.Handles.Close(it.Sub.Handle);
        }

        return true;
    }

    /// <summary>Enables, disables or grays a menu item.</summary>
    [Export]
    public static int EnableMenuItem(uint menu, uint item, uint flags)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, flags) : null;
        if (at == null)
        {
            return -1;
        }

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

    /// <summary>Inserts an item before another item of a menu.</summary>
    [Export]
    public static bool InsertMenuA(uint menu, uint position, uint flags, uint id, uint item)
    {
        var m = Menu(menu);
        if (m == null)
        {
            return FailB(1401);
        }

        var it = MakeItem(flags & ~MF_BYPOSITION, id, item, false);
        if (position == 0xFFFFFFFF)
        {
            m.Items.Add(it);
            return true;
        }

        var at = FindItem(m, position, flags);
        if (at == null)
        {
            m.Items.Add(it);
        }
        else
        {
            at.Value.menu.Items.Insert(at.Value.index, it);
        }

        return true;
    }

    /// <summary>Inserts an item before another item of a menu.</summary>
    [Export]
    public static bool InsertMenuW(uint menu, uint position, uint flags, uint id, uint item)
    {
        var m = Menu(menu);
        if (m == null)
        {
            return FailB(1401);
        }

        var it = MakeItem(flags & ~MF_BYPOSITION, id, item, true);
        if (position == 0xFFFFFFFF)
        {
            m.Items.Add(it);
            return true;
        }

        var at = FindItem(m, position, flags);
        if (at == null)
        {
            m.Items.Add(it);
        }
        else
        {
            at.Value.menu.Items.Insert(at.Value.index, it);
        }

        return true;
    }

    /// <summary>Replaces a menu item.</summary>
    [Export]
    public static bool ModifyMenuA(uint menu, uint position, uint flags, uint id, uint item)
    {
        var m = Menu(menu);
        var at = m == null ? null : FindItem(m, position, flags);
        if (at == null)
        {
            return false;
        }

        at.Value.menu.Items[at.Value.index] = MakeItem(flags & ~MF_BYPOSITION, id, item, false);
        return true;
    }

    /// <summary>Replaces a menu item.</summary>
    [Export]
    public static bool ModifyMenuW(uint menu, uint position, uint flags, uint id, uint item)
    {
        var m = Menu(menu);
        var at = m == null ? null : FindItem(m, position, flags);
        if (at == null)
        {
            return false;
        }

        at.Value.menu.Items[at.Value.index] = MakeItem(flags & ~MF_BYPOSITION, id, item, true);
        return true;
    }

    /// <summary>Removes a menu item (a submenu is kept).</summary>
    [Export]
    public static bool RemoveMenu(uint menu, uint position, uint flags)
    {
        var m = Menu(menu);
        var at = m == null ? null : FindItem(m, position, flags);
        if (at == null)
        {
            return false;
        }

        at.Value.menu.Items.RemoveAt(at.Value.index);
        return true;
    }

    /// <summary>Sets the check-mark bitmaps of a menu item (not drawn headless).</summary>
    [Export]
    public static bool SetMenuItemBitmaps(uint menu, uint position, uint flags, uint uncheckedBitmap, uint checkedBitmap) => Menu(menu) is { } m && FindItem(m, position, flags) != null;
}
