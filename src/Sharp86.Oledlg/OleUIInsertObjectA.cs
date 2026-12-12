using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Oledlg;

/// <summary>Shows the OLE dialog InsertObject (OLEUI_CANCEL: there is no user headless).</summary>
[Dll("oledlg.dll"), Ordinal(3)]
public static class OleUIInsertObjectA
{
    public static uint Call(uint p) => 2;
}
