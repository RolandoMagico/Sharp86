using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Starts a timer (tolerance is ignored).</summary>
[Dll("user32.dll")]
public static class SetCoalescableTimer
{
    public static uint Call(uint hwnd, uint id, uint ms, uint proc, uint tolerance) => SetTimerCore(hwnd, id, ms, proc);
}
