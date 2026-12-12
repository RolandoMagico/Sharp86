using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Loads a menu from the module's resources.</summary>
[Dll("user32.dll")]
public static class LoadMenuA
{
    public static uint Call(uint hInstance, uint name) => LoadMenuCore(hInstance, name, false);
}
