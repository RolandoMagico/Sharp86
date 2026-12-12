using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Default window procedure of dialogs: calls the DLGPROC and implements the dialog behaviour.</summary>
[Dll("user32.dll")]
public static class DefDlgProcA
{
    public static uint Call(uint hDlg, uint msg, uint wp, uint lp) => DefDlgProcCore(hDlg, msg, wp, lp, false);
}
