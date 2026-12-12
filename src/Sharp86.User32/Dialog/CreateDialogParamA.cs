using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Creates a modeless dialog from a resource.</summary>
[Dll("user32.dll")]
public static class CreateDialogParamA
{
    public static uint Call(uint hInstance, uint name, uint owner, uint dlgProc, uint param)
    {
        uint t = DialogTemplate(hInstance, name, false);
        return t == 0 ? 0 : CreateDialogCore(hInstance, t, owner, dlgProc, param, false, modal: false);
    }
}
