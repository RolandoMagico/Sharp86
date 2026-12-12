using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Creates a menu from a menu template in memory.</summary>
[Dll("user32.dll")]
public static class LoadMenuIndirectA
{
    public static uint Call(uint template) => LoadMenuIndirectCore(template);
}
