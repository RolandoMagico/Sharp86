using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;
using G = Sharp86.Gdi32.Gdi32Shared;

namespace Sharp86.User32;

/// <summary>Registers a window class (WNDCLASSEX, with small icon). Returns the class atom.</summary>
[Dll("user32.dll")]
public static class RegisterClassExA
{
    public static uint Call(uint wc) => RegisterClassCore(wc + 4, true, false);
}
