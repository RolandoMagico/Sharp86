using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Oledlg;

/// <summary>Shows an OLE prompt (OLEUI_CANCEL headless).</summary>
[Dll("oledlg.dll"), Ordinal(10)]
public static class OleUIPromptUserA
{
    public static uint Call(uint c, int template, uint hwnd) => 2;
}
