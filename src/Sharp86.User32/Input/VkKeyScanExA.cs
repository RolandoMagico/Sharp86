using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

/// <summary>Translates a character into a virtual-key code and shift state (US keyboard layout).</summary>
[Dll("user32.dll")]
public static class VkKeyScanExA
{
    public static uint Call(uint ch, uint layout) => VkKeyScanCore((char)ch);
}
