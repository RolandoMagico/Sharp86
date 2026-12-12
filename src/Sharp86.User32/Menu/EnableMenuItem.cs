using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Enables, disables or grays a menu item.</summary>
[Dll("user32.dll")]
public static class EnableMenuItem
{
    public static int Call(uint menu, uint item, uint flags)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, flags) : null;
        if (at == null) return -1;
        var it = at.Value.menu.Items[at.Value.index];
        int old = (int)(it.Flags & (MF_GRAYED | MF_DISABLED));
        it.Flags = (it.Flags & ~(MF_GRAYED | MF_DISABLED)) | (flags & (MF_GRAYED | MF_DISABLED));
        return old;
    }
}
