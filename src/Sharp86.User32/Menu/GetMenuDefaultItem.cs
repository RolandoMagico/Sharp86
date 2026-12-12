using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the default item of a menu (none).</summary>
[Dll("user32.dll")]
public static class GetMenuDefaultItem
{
    public static uint Call(uint menu, uint byPosition, uint flags) => 0xFFFFFFFF;
}
