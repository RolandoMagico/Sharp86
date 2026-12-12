using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Replaces a menu item.</summary>
[Dll("user32.dll")]
public static class ModifyMenuA
{
    public static bool Call(uint menu, uint position, uint flags, uint id, uint item)
    {
        var m = Menu(menu);
        var at = m == null ? null : FindItem(m, position, flags);
        if (at == null) return false;
        at.Value.menu.Items[at.Value.index] = MakeItem(flags & ~MF_BYPOSITION, id, item, false);
        return true;
    }
}
