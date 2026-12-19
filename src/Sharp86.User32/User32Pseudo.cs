using Sharp86.Runtime;

namespace Sharp86.Dlls;

/// <summary>
/// Pseudo DLL for guest-callable functions that are not exports of the real user32.dll. They need a guest address,
/// but must not be visible to programs as functions of user32.dll.
/// </summary>
[Dll(User32.PseudoDll)]
public static class User32Pseudo
{
    /// <summary>Window procedure of the system control classes (BUTTON, EDIT, STATIC, LISTBOX, COMBOBOX), so that subclassed controls can call it through CallWindowProc.</summary>
    [Export]
    public static uint ControlWindowProc(uint hwnd, uint msg, uint wp, uint lp) =>
        User32.ControlProcCore(hwnd, msg, wp, lp, User32.Win(hwnd)?.Wide ?? true);
}
