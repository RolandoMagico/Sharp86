using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Checks one radio button of a group and unchecks the others.</summary>
[Dll("user32.dll")]
public static class CheckRadioButton
{
    public static bool Call(uint hDlg, int first, int last, int check)
    {
        var d = Win(hDlg);
        if (d == null) return false;
        foreach (var c in d.Children.Where(c => (int)c.Id >= first && (int)c.Id <= last))
            Send(c, BM_SETCHECK, (int)c.Id == check ? 1u : 0u, 0);
        return true;
    }
}
