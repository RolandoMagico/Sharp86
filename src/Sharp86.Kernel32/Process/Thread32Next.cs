using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Returns the next thread of a snapshot.</summary>
[Dll("kernel32.dll")]
public static class Thread32Next
{
    public static bool Call(uint h, uint te) => NextThread(h, te, false);
}
