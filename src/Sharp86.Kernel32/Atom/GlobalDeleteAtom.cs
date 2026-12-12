using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Decrements the reference count of an atom (returns 0 on success).</summary>
[Dll("kernel32.dll")]
public static class GlobalDeleteAtom
{
    public static uint Call(uint atom) => Atoms(true).Delete((ushort)atom) ? 0u : atom;
}
