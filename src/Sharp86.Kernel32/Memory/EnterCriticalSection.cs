using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class EnterCriticalSection
{
    public static void Call(uint cs)
    {
        M.Write32(cs + 8, M.Read32(cs + 8) + 1); // RecursionCount
        M.Write32(cs + 12, E.ThreadId); // OwningThread
    }
}
