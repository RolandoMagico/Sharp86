using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Checks one item of a range and unchecks the others.</summary>
[Dll("user32.dll")]
public static class CheckMenuRadioItem
{
    public static bool Call(uint menu, uint first, uint last, uint check, uint flags)
    {
        var m = Menu(menu);
        if (m == null) return false;
        for (uint i = first; i <= last; i++)
            if (FindItem(m, i, flags) is { } at)
            {
                var it = at.menu.Items[at.index];
                it.Flags = i == check ? it.Flags | MF_CHECKED : it.Flags & ~MF_CHECKED;
            }
        return true;
    }
}
