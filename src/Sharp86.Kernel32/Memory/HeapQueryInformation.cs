using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class HeapQueryInformation
{
    public static bool Call(uint h, uint cls, uint info, uint len, uint ret)
    {
        if (info != 0)
            M.Write32(info, 2);
        return true;
    }
}
