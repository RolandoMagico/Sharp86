using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

/// <summary>Handles keyboard navigation for a dialog (Enter, Escape, Tab) and dispatches its other messages.</summary>
[Dll("user32.dll")]
public static class IsDialogMessageA
{
    public static bool Call(uint hDlg, uint pMsg) => pMsg != 0 && DialogMessageCore(hDlg, ReadMsg(pMsg), false);
}
