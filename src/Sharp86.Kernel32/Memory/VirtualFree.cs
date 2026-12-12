using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class VirtualFree
{
    public static bool Call(uint addr, uint size, uint type)
    {
        if ((type & 0x8000) != 0)
            return E.Space.Release(addr) || FailB(487); // MEM_RELEASE
        if ((type & 0x4000) != 0)
        {
            E.Space.Decommit(addr, size);
            return true;
        } // MEM_DECOMMIT

        return FailB(ERROR_INVALID_PARAMETER);
    }
}
