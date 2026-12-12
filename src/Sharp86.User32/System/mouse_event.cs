using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Synthesizes mouse input (ignored headless).</summary>
[Dll("user32.dll")]
public static class mouse_event
{
    public static void Call(uint flags, uint dx, uint dy, uint data, uint extra) { }
}
