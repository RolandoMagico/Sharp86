using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetSystemInfo
{
    public static void Call(uint p)
    {
        M.Fill(p, 0, 36);
        M.Write16(p, 0);
        M.Write32(p + 4, 0x1000);
        M.Write32(p + 8, 0x10000);
        M.Write32(p + 12, 0x7FFEFFFF);
        M.Write32(p + 16, 1);
        M.Write32(p + 20, 1);
        M.Write32(p + 24, 586);
        M.Write32(p + 28, 0x10000);
        M.Write16(p + 32, 6);
        M.Write16(p + 34, 0x0F06);
    }
}
