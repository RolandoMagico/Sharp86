using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Destroys a menu.</summary>
[Dll("user32.dll")]
public static class DestroyMenu
{
    public static bool Call(uint menu) => Menu(menu) != null && E.Handles.Close(menu);
}
