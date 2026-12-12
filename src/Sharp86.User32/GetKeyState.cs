using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

/// <summary>Returns the state of a key as of the last input message: bit 15 = down, bit 0 = toggled (Caps Lock, …).</summary>
[Dll("user32.dll")]
public static class GetKeyState
{
    public static int Call(int vk) => KeyStateOf(vk);
}
