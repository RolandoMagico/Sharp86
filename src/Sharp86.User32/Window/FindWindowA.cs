using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Finds a top-level window by class name and/or title.</summary>
[Dll("user32.dll")]
public static class FindWindowA
{
    public static uint Call(uint className, uint title) => FindWindowCore(0, 0, className, title, false)?.Handle ?? 0;
}
