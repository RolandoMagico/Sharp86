using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.User32.User32Shared;

namespace Sharp86.User32;

/// <summary>Returns the size of the menu check-mark bitmap.</summary>
[Dll("user32.dll")]
public static class GetMenuCheckMarkDimensions
{
    public static int Call() => (13 << 16) | 13;
}
