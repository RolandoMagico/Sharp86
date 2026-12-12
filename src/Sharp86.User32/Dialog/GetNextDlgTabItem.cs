using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the next (or previous) control with WS_TABSTOP.</summary>
[Dll("user32.dll")]
public static class GetNextDlgTabItem
{
    public static uint Call(uint hDlg, uint ctl, bool previous)
    {
        var d = Win(hDlg);
        if (d == null) return 0;
        var tabs = d.Children.Where(c => (c.Style & 0x10000) != 0 && c.Visible && (c.Style & WS_DISABLED) == 0).ToList();
        if (tabs.Count == 0) return 0;
        int i = tabs.FindIndex(c => c.Handle == ctl);
        int n = i < 0 ? (previous ? tabs.Count - 1 : 0) : (i + (previous ? tabs.Count - 1 : 1)) % tabs.Count;
        return tabs[n].Handle;
    }
}
