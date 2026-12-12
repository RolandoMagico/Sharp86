using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Removes a menu item and destroys its submenu.</summary>
[Dll("user32.dll")]
public static class DeleteMenu
{
    public static bool Call(uint menu, uint position, uint flags)
    {
        var m = Menu(menu);
        var at = m == null ? null : FindItem(m, position, flags);
        if (at == null) return false;
        var it = at.Value.menu.Items[at.Value.index];
        at.Value.menu.Items.RemoveAt(at.Value.index);
        if (it.Sub != null) E.Handles.Close(it.Sub.Handle);
        return true;
    }
}
