using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Comdlg32;

/// <summary>Shows the PageSetupDlg dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
[Dll("comdlg32.dll")]
public static class PageSetupDlgA
{
    public static bool Call(uint p) => false;
}
