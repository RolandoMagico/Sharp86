using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class LeaveCriticalSection
{
    public static void Call(uint cs)
    {
        uint n = M.Read32(cs + 8);
        if (n > 0)
            n--;
        M.Write32(cs + 8, n);
        if (n == 0)
            M.Write32(cs + 12, 0);
    }
}
