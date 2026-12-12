using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GlobalMemoryStatus
{
    public static void Call(uint p)
    {
        M.Write32(p, 32);
        M.Write32(p + 4, 30);
        M.Write32(p + 8, 0x7FFFFFFF);
        M.Write32(p + 12, 0x40000000);
        M.Write32(p + 16, 0x7FFFFFFF);
        M.Write32(p + 20, 0x40000000);
        M.Write32(p + 24, 0x7FFE0000);
        M.Write32(p + 28, 0x40000000);
    }
}
