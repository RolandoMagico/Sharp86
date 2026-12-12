using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Comdlg32;

/// <summary>Shows the Replace dialog (not available headless).</summary>
[Dll("comdlg32.dll")]
public static class ReplaceTextA
{
    public static uint Call(uint p) => 0;
}
