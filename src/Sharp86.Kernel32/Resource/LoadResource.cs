using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Returns the address of a resource's data (the resource is already mapped with its module).</summary>
[Dll("kernel32.dll")]
public static class LoadResource
{
    public static uint Call(uint hModule, uint hResInfo)
    {
        uint b = Res.ModuleBase(hModule);
        return hResInfo == 0 || b == 0 ? Fail(ERROR_INVALID_HANDLE) : PeResources.Data(M, b, hResInfo).data;
    }
}
