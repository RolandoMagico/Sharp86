using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

/// <summary>Registers a system-wide hot key (it never fires: there is no keyboard input headless).</summary>
[Dll("user32.dll")]
public static class RegisterHotKey
{
    public static bool Call(uint hwnd, int id, uint modifiers, uint vk) => true;
}
