using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sets the DPI awareness of the thread and returns the previous context.</summary>
[Dll("user32.dll")]
public static class SetThreadDpiAwarenessContext
{
    public static uint Call(uint context) => 0x12;
}
