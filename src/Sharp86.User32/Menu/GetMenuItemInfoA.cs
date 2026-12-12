using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns information about a menu item (type, state, ID, submenu, text).</summary>
[Dll("user32.dll")]
public static class GetMenuItemInfoA
{
    public static bool Call(uint menu, uint item, bool byPosition, uint mii)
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
}
