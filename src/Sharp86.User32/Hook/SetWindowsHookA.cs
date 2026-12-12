using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Installs a hook procedure (Windows 3.x API).</summary>
[Dll("user32.dll")]
public static class SetWindowsHookA
{
    public static uint Call(int type, uint proc) => SetHook(type, proc, 0, E.ThreadId, false);
}
