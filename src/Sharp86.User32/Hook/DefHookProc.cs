using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Passes a hook call on to the next hook (Windows 3.x API).</summary>
[Dll("user32.dll")]
public static class DefHookProc
{
    public static uint Call(int code, uint wp, uint lp, uint phhook) => CallNextHook(phhook != 0 ? M.Read32(phhook) : 0, code, wp, lp);
}
