using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Passes a hook call on to the next hook in the chain.</summary>
[Dll("user32.dll")]
public static class CallNextHookEx
{
    public static uint Call(uint hhook, int code, uint wp, uint lp) => CallNextHook(hhook, code, wp, lp);
}
