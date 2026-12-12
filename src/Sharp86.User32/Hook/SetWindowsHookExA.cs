using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Installs a hook procedure at the start of a hook chain (WH_CBT, WH_CALLWNDPROC, WH_GETMESSAGE, WH_MSGFILTER, …).</summary>
[Dll("user32.dll")]
public static class SetWindowsHookExA
{
    public static uint Call(int type, uint proc, uint module, uint threadId) => SetHook(type, proc, module, threadId, false);
}
