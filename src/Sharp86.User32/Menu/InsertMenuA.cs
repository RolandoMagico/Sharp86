using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Inserts an item before another item of a menu.</summary>
[Dll("user32.dll")]
public static class InsertMenuA
{
    public static bool Call(uint menu, uint position, uint flags, uint id, uint item)
    {
        var m = Menu(menu);
        if (m == null) return FailB(1401);
        var it = MakeItem(flags & ~MF_BYPOSITION, id, item, false);
        if (position == 0xFFFFFFFF) { m.Items.Add(it); return true; }
        var at = FindItem(m, position, flags);
        if (at == null) m.Items.Add(it); else at.Value.menu.Items.Insert(at.Value.index, it);
        return true;
    }
}
