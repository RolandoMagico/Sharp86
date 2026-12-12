using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

/// <summary>Opens a WinHelp file (help cannot be shown; the call succeeds).</summary>
[Dll("user32.dll")]
public static class WinHelpA
{
    public static bool Call(uint hwnd, uint file, uint command, uint data)
    {
        Trace($"WinHelp(\"{ReadText(file, false)}\", 0x{command:X}) – help files cannot be shown");
        return true;
    }
}
