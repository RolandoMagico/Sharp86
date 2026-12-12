using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Unloads COM DLLs that are no longer in use.</summary>
[Dll("ole32.dll")]
public static class CoFreeUnusedLibrariesEx
{
    public static void Call(uint delay, uint reserved) { }
}
