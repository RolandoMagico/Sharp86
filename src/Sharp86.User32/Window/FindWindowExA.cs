using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Finds a child (or top-level) window by class name and/or title, after a given window.</summary>
[Dll("user32.dll")]
public static class FindWindowExA
{
    public static uint Call(uint parent, uint after, uint className, uint title) => FindWindowCore(parent, after, className, title, false)?.Handle ?? 0;
}
