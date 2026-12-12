using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

/// <summary>Makes a desktop visible and active.</summary>
[Dll("user32.dll")]
public static class SwitchDesktop
{
    public static bool Call(uint desktop) => true;
}
