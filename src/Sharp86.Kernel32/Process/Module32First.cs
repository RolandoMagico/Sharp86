using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Returns the first module of a snapshot.</summary>
[Dll("kernel32.dll")]
public static class Module32First
{
    public static bool Call(uint h, uint me) => NextModule(h, me, true, false);
}
