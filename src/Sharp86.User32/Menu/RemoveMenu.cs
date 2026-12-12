using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Removes a menu item (a submenu is kept).</summary>
[Dll("user32.dll")]
public static class RemoveMenu
{
    public static bool Call(uint menu, uint position, uint flags)
    {
        var m = Menu(menu);
        var at = m == null ? null : FindItem(m, position, flags);
        if (at == null) return false;
        at.Value.menu.Items.RemoveAt(at.Value.index);
        return true;
    }
}
