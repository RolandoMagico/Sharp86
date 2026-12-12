using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Unregisters a window class that has no windows left.</summary>
[Dll("user32.dll")]
public static class UnregisterClassA
{
    public static bool Call(uint name, uint hInstance)
    {
        var c = FindClass(name, false);
        if (c == null || c.System) return FailB(ERROR_CLASS_DOES_NOT_EXIST);
        if (AllWindows().Any(w => w.Class == c)) return FailB(1412); // ERROR_CLASS_HAS_WINDOWS
        Ui.Classes.Remove(c.Name);
        return true;
    }
}
