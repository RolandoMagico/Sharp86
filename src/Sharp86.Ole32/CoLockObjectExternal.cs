using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Keeps an object alive for external references.</summary>
[Dll("ole32.dll")]
public static class CoLockObjectExternal
{
    public static uint Call(uint unk, bool fLock, bool lastUnlock) => S_OK;
}
