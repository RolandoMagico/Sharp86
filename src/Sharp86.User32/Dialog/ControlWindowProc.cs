using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Window procedure of the system control classes (BUTTON, EDIT, STATIC, LISTBOX, COMBOBOX). Not a Windows export: it lives in a pseudo DLL so that subclassed controls can call it through CallWindowProc.</summary>
[Dll("sharp86-user32.dll")]
public static class ControlWindowProc
{
    public static uint Call(uint hwnd, uint msg, uint wp, uint lp) => ControlProcCore(hwnd, msg, wp, lp, Win(hwnd)?.Wide ?? true);
}
