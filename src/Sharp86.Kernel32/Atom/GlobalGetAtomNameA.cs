using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Returns the string of an atom.</summary>
[Dll("kernel32.dll")]
public static class GlobalGetAtomNameA
{
    public static uint Call(uint atom, uint buf, int size) => GetAtomNameCore(atom, buf, size, false, true);
}
