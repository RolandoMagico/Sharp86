using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Comdlg32;

/// <summary>Returns the error of the last common dialog (0: cancelled by the user).</summary>
[Dll("comdlg32.dll")]
public static class CommDlgExtendedError
{
    public static uint Call() => 0;
}
