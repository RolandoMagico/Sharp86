using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Destroys an icon.</summary>
[Dll("user32.dll")]
public static class DestroyIcon
{
    public static bool Call(uint icon) => true;
}
