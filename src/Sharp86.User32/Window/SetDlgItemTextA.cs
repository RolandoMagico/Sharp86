using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sets the text of a dialog control.</summary>
[Dll("user32.dll")]
public static class SetDlgItemTextA
{
    public static bool Call(uint hDlg, int id, uint text) => Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id) is { } c ? Send(c, WM_SETTEXT, 0, text, false) != 0 : FailB(1421);
}
