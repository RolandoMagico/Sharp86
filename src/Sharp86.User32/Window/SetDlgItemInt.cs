using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sets the text of a dialog control to a number.</summary>
[Dll("user32.dll")]
public static class SetDlgItemInt
{
    public static bool Call(uint hDlg, int id, uint value, bool signed)
    {
        var c = Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id);
        if (c == null) return FailB(1421);
        uint p = AllocText(signed ? ((int)value).ToString() : value.ToString(), false);
        Send(c, WM_SETTEXT, 0, p, false);
        E.ProcessHeap.Free(p);
        return true;
    }
}
