using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Creates a modeless dialog from a template in memory.</summary>
[Dll("user32.dll")]
public static class CreateDialogIndirectParamA
{
    public static uint Call(uint hInstance, uint template, uint owner, uint dlgProc, uint param) => CreateDialogCore(hInstance, template, owner, dlgProc, param, false, modal: false);
}
