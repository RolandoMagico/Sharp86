using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sets the check state of a button control.</summary>
[Dll("user32.dll")]
public static class CheckDlgButton
{
    public static bool Call(uint hDlg, int id, uint check) => Win(hDlg)?.Children.FirstOrDefault(c => (int)c.Id == id) is { } c && Send(c, BM_SETCHECK, check, 0) == 0;
}
