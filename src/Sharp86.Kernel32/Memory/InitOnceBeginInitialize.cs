using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class InitOnceBeginInitialize
{
    public static bool Call(uint once, uint flags, uint pPending, uint ctx)
    {
        bool done = M.Read32(once) == 2;
        M.Write32(pPending, done ? 0u : 1u);
        return true;
    }
}
