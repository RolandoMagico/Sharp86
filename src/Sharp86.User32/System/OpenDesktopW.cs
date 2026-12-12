using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

/// <summary>Opens a desktop (there is only the input desktop).</summary>
[Dll("user32.dll")]
public static class OpenDesktopW
{
    public static uint Call(uint name, uint flags, bool inherit, uint access) => DesktopObjectHandle;
}
