using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Inserts a menu item described by a MENUITEMINFO.</summary>
[Dll("user32.dll")]
public static class InsertMenuItemA
{
    public static bool Call(uint menu, uint item, bool byPosition, uint mii)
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
}
