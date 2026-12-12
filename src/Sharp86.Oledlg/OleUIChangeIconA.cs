using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Oledlg;

/// <summary>Shows the OLE dialog ChangeIcon (OLEUI_CANCEL: there is no user headless).</summary>
[Dll("oledlg.dll"), Ordinal(6)]
public static class OleUIChangeIconA
{
    public static uint Call(uint p) => 2;
}
