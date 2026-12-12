using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the flags of a menu item.</summary>
[Dll("user32.dll")]
public static class GetMenuState
{
    public static uint Call(uint menu, uint item, uint flags)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, flags) : null;
        if (at == null) return 0xFFFFFFFF;
        var it = at.Value.menu.Items[at.Value.index];
        return it.Sub != null ? (uint)(it.Sub.Items.Count << 8) | (it.Flags & 0xFF) | MF_POPUP : it.Flags & 0xFFFF;
    }
}
