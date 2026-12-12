using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Shows a modal dialog from a resource and returns the value passed to EndDialog.</summary>
[Dll("user32.dll")]
public static class DialogBoxParamA
{
    public static int Call(uint hInstance, uint name, uint owner, uint dlgProc, uint param)
    {
        uint t = DialogTemplate(hInstance, name, false);
        return t == 0 ? -1 : (int)DialogBoxCore(hInstance, t, owner, dlgProc, param, false);
    }
}
