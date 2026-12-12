using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the next (or previous) control of a group.</summary>
[Dll("user32.dll")]
public static class GetNextDlgGroupItem
{
    public static uint Call(uint hDlg, uint ctl, bool previous)
    {
        var d = Win(hDlg);
        if (d == null || d.Children.Count == 0) return 0;
        int i = d.Children.FindIndex(c => c.Handle == ctl);
        int n = i < 0 ? 0 : (i + (previous ? d.Children.Count - 1 : 1)) % d.Children.Count;
        return d.Children[n].Handle;
    }
}
