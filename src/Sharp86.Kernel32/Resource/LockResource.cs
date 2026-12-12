using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Returns a pointer to resource data (identical to the HGLOBAL from LoadResource).</summary>
[Dll("kernel32.dll")]
public static class LockResource
{
    public static uint Call(uint hResData) => hResData;
}
