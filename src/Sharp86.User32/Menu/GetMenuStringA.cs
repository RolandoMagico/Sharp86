using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Copies the text of a menu item.</summary>
[Dll("user32.dll")]
public static class GetMenuStringA
{
    public static int Call(uint menu, uint item, uint buf, int max, uint flags)
    {
        var at = Menu(menu) is { } m ? FindItem(m, item, flags) : null;
        if (at == null) return 0;
        string t = at.Value.menu.Items[at.Value.index].Text;
        return buf == 0 ? t.Length : WriteText(buf, t, (uint)Math.Max(0, max), false);
    }
}
