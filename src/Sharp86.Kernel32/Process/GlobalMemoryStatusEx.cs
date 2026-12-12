using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GlobalMemoryStatusEx
{
    public static bool Call(uint p)
    {
        M.Write32(p + 4, 30);
        M.Write64(p + 8, 2UL << 30);
        M.Write64(p + 16, 1UL << 30);
        M.Write64(p + 24, 4UL << 30);
        M.Write64(p + 32, 3UL << 30);
        M.Write64(p + 40, 2UL << 30);
        M.Write64(p + 48, 1UL << 30);
        M.Write64(p + 56, 0);
        return true;
    }
}
