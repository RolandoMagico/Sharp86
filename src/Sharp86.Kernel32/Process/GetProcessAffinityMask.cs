using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetProcessAffinityMask
{
    public static bool Call(uint h, uint proc, uint sys)
    {
        M.Write32(proc, 1);
        M.Write32(sys, 1);
        return true;
    }
}
