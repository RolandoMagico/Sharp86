using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Returns the command ID of the item at a position.</summary>
[Dll("user32.dll")]
public static class GetMenuItemID
{
    public static uint Call(uint menu, int position) => Menu(menu) is { } m && position >= 0 && position < m.Items.Count && m.Items[position].Sub == null ? m.Items[position].Id : 0xFFFFFFFF;
}
