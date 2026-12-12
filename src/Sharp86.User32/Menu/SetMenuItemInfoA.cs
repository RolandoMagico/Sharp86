using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Changes a menu item (type, state, ID, submenu, text).</summary>
[Dll("user32.dll")]
public static class SetMenuItemInfoA
{
    public static bool Call(uint menu, uint item, bool byPosition, uint mii)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, byPosition ? MF_BYPOSITION : 0) : null;
        if (at == null) return FailB(1456);
        var it = at.Value.menu.Items[at.Value.index];
        uint mask = M.Read32(mii + 4);
        if ((mask & 0x110) != 0) it.Flags = (it.Flags & ~(MF_SEPARATOR | 0x4 | 0x100)) | (M.Read32(mii + 8) & (MF_SEPARATOR | 0x4 | 0x100));
        if ((mask & 0x1) != 0) it.Flags = (it.Flags & ~(MF_GRAYED | MF_DISABLED | MF_CHECKED)) | (M.Read32(mii + 12) & (MF_GRAYED | MF_DISABLED | MF_CHECKED));
        if ((mask & 0x2) != 0) it.Id = M.Read32(mii + 16);
        if ((mask & 0x4) != 0) { it.Sub = Menu(M.Read32(mii + 20)); if (it.Sub != null) it.Flags |= MF_POPUP; }
        if ((mask & 0x50) != 0 && (it.Flags & MF_SEPARATOR) == 0) it.Text = ReadText(M.Read32(mii + 36), false);
        return true;
    }
}
