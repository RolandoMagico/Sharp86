using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the cursor position at the last message retrieved.</summary>
[Dll("user32.dll")]
public static class GetMessagePos
{
    public static uint Call() => (uint)(Ui.Last.X & 0xFFFF) | ((uint)Ui.Last.Y << 16);
}
