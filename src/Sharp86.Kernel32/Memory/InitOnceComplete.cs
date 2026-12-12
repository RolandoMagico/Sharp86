using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class InitOnceComplete
{
    public static bool Call(uint once, uint flags, uint ctx)
    {
        M.Write32(once, 2);
        return true;
    }
}
