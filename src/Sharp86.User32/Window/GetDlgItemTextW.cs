using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Copies the text of a dialog control.</summary>
[Dll("user32.dll")]
public static class GetDlgItemTextW
{
    public static uint Call(uint hDlg, int id, uint buf, int max) => Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id) is { } c ? Send(c, WM_GETTEXT, (uint)Math.Max(0, max), buf, true) : Fail(1421);
}
