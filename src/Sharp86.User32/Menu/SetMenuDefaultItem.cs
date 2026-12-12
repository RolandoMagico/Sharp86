using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Sets the default item of a menu (drawn bold on Windows).</summary>
[Dll("user32.dll")]
public static class SetMenuDefaultItem
{
    public static bool Call(uint menu, uint item, uint byPosition) => Menu(menu) != null;
}
