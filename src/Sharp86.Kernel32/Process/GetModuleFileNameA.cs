using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetModuleFileNameA
{
    public static uint Call(uint hModule, uint buf, uint size)
    {
        if (E.ModuleByHandle(hModule) == null)
            return Fail(ERROR_MOD_NOT_FOUND);
        return OutTruncA(ModulePath(hModule), buf, size);
    }
}
