using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Finds a resource in a module (hModule 0 = the EXE). Returns the HRSRC or 0 (ERROR_RESOURCE_TYPE_NOT_FOUND).</summary>
[Dll("kernel32.dll")]
public static class FindResourceA
{
    public static uint Call(uint hModule, uint name, uint type)
    {
        uint h = Res.Find(hModule, Res.Id(type, false), Res.Id(name, false));
        return h != 0 ? h : Fail(1813);
    }
}
