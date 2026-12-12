using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Adds a string to the local atom table.</summary>
[Dll("kernel32.dll")]
public static class AddAtomA
{
    public static uint Call(uint name) => AddAtomCore(name, false, false);
}
