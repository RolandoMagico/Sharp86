using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Removes a hook procedure (Windows 3.x API).</summary>
[Dll("user32.dll")]
public static class UnhookWindowsHook
{
    public static bool Call(int type, uint proc)
    {
        if (HookObjects(type).FirstOrDefault(h => h.Proc == proc) is { } hook) return Unhook(hook.Handle);
        return false;
    }
}
