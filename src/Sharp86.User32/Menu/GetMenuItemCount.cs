using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the number of items in a menu.</summary>
[Dll("user32.dll")]
public static class GetMenuItemCount
{
    public static int Call(uint menu) => Menu(menu)?.Items.Count ?? -1;
}
