using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

/// <summary>Sets the check-mark bitmaps of a menu item (not drawn headless).</summary>
[Dll("user32.dll")]
public static class SetMenuItemBitmaps
{
    public static bool Call(uint menu, uint position, uint flags, uint uncheckedBitmap, uint checkedBitmap) => Menu(menu) is { } m && FindItem(m, position, flags) != null;
}
