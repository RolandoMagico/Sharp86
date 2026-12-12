using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Comdlg32;

/// <summary>Shows the ChooseFont dialog. There is no user headless: it reports "cancelled" (CommDlgExtendedError 0).</summary>
[Dll("comdlg32.dll")]
public static class ChooseFontW
{
    public static bool Call(uint p) => false;
}
