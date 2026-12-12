using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the window menu (system menu) of a window.</summary>
[Dll("user32.dll")]
public static class GetSystemMenu
{
    public static uint Call(uint hwnd, bool revert)
    {
        var w = Win(hwnd);
        if (w == null || revert) return 0;
        if (w.Props.TryGetValue("sharp86.sysmenu", out uint h)) return h;
        var m = NewMenu(true);
        foreach (var (id, text) in new[] { (0xF120u, "&Restore"), (0xF010u, "&Move"), (0xF000u, "&Size"), (0xF020u, "Mi&nimize"), (0xF030u, "Ma&ximize"), (0u, ""), (0xF060u, "&Close\tAlt+F4") })
            m.Items.Add(new MenuItem { Id = id, Text = text, Flags = id == 0 ? MF_SEPARATOR : 0 });
        w.Props["sharp86.sysmenu"] = m.Handle;
        return m.Handle;
    }
}
