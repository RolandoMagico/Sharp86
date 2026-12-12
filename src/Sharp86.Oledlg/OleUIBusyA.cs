using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Oledlg;

/// <summary>Shows the OLE dialog Busy (OLEUI_CANCEL: there is no user headless).</summary>
[Dll("oledlg.dll"), Ordinal(8)]
public static class OleUIBusyA
{
    public static uint Call(uint p) => 2;
}
