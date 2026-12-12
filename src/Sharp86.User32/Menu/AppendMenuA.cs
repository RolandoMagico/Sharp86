using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Adds an item, separator or submenu at the end of a menu.</summary>
[Dll("user32.dll")]
public static class AppendMenuA
{
    public static bool Call(uint menu, uint flags, uint id, uint item)
    {
        var m = Menu(menu);
        if (m == null) return FailB(1401); // ERROR_INVALID_MENU_HANDLE
        m.Items.Add(MakeItem(flags, id, item, false));
        return true;
    }
}
