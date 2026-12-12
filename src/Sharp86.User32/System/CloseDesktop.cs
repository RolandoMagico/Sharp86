using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

/// <summary>Closes a desktop handle.</summary>
[Dll("user32.dll")]
public static class CloseDesktop
{
    public static bool Call(uint desktop) => true;
}
