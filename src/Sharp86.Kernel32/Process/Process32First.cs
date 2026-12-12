using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Returns the first process of a snapshot.</summary>
[Dll("kernel32.dll")]
public static class Process32First
{
    public static bool Call(uint h, uint pe) => NextProcess(h, pe, true, false);
}
