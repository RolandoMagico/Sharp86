using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Calls the window procedure (or TIMERPROC) for a message.</summary>
[Dll("user32.dll")]
public static class DispatchMessageA
{
    public static uint Call(uint pMsg) => DispatchCore(ReadMsg(pMsg), false);
}
