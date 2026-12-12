using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the check state of a button control.</summary>
[Dll("user32.dll")]
public static class IsDlgButtonChecked
{
    public static uint Call(uint hDlg, int id) => Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id) is { } c ? Send(c, BM_GETCHECK, 0, 0) : 0;
}
