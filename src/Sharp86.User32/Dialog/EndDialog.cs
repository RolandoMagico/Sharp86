using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Ends a modal dialog (the modal loop returns the result).</summary>
[Dll("user32.dll")]
public static class EndDialog
{
    public static bool Call(uint hDlg, int result) => EndDialogCore(hDlg, (uint)result);
}
