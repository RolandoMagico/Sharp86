using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

/// <summary>Returns the desktop of a thread.</summary>
[Dll("user32.dll")]
public static class GetThreadDesktop
{
    public static uint Call(uint threadId) => DesktopObjectHandle;
}
