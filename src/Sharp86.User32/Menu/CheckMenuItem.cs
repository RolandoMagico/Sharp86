using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sets or clears the check mark of a menu item.</summary>
[Dll("user32.dll")]
public static class CheckMenuItem
{
    public static uint Call(uint menu, uint item, uint flags)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, flags) : null;
        if (at == null) return 0xFFFFFFFF;
        var it = at.Value.menu.Items[at.Value.index];
        uint old = it.Flags & MF_CHECKED;
        it.Flags = (it.Flags & ~MF_CHECKED) | (flags & MF_CHECKED);
        return old;
    }
}
