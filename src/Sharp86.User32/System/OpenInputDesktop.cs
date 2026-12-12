using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

/// <summary>Opens the desktop that receives user input.</summary>
[Dll("user32.dll")]
public static class OpenInputDesktop
{
    public static uint Call(uint flags, bool inherit, uint access) => DesktopObjectHandle;
}
