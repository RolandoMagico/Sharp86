using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the monitor at a point (there is one monitor).</summary>
[Dll("user32.dll")]
public static class MonitorFromPoint
{
    public static uint Call(int x, int y, uint flags) => MonitorHandle;
}
