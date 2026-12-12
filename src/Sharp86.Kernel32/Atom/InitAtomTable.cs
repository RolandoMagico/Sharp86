using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Initializes the local atom table.</summary>
[Dll("kernel32.dll")]
public static class InitAtomTable
{
    public static bool Call(uint size) => true;
}
