using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the child window with the given control ID.</summary>
[Dll("user32.dll")]
public static class GetDlgItem
{
    public static uint Call(uint hDlg, int id) => Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id)?.Handle ?? Fail(1421);
}
