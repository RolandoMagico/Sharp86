using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns a related window (sibling, owner or first child) in z-order.</summary>
[Dll("user32.dll")]
public static class GetWindow
{
    public static uint Call(uint hwnd, uint cmd)
    {
        if (hwnd == DesktopHandle) return cmd == 5 ? Ui.TopLevel.FirstOrDefault()?.Handle ?? 0 : 0;
        var w = Win(hwnd);
        if (w == null) return Fail(ERROR_INVALID_WINDOW_HANDLE);
        var sib = Siblings(w).ToList();
        int i = sib.IndexOf(w);
        return cmd switch
        {
            0 => sib.FirstOrDefault()?.Handle ?? 0,                        // GW_HWNDFIRST
            1 => sib.LastOrDefault()?.Handle ?? 0,                         // GW_HWNDLAST
            2 => i + 1 < sib.Count ? sib[i + 1].Handle : 0,                // GW_HWNDNEXT
            3 => i > 0 ? sib[i - 1].Handle : 0,                            // GW_HWNDPREV
            4 => w.IsChildWindow ? 0 : w.Owner,                            // GW_OWNER
            5 => w.Children.FirstOrDefault()?.Handle ?? 0,                 // GW_CHILD
            6 => Ui.TopLevel.FirstOrDefault(t => t.Owner == hwnd && t.Visible)?.Handle ?? 0, // GW_ENABLEDPOPUP
            _ => 0,
        };
    }
}
