using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Checks for pending mouse or keyboard input (none headless).</summary>
[Dll("user32.dll")]
public static class GetInputState
{
    public static bool Call() => false;
}
