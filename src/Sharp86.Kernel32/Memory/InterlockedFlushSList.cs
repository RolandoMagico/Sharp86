using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class InterlockedFlushSList
{
    public static uint Call(uint p)
    {
        uint first = M.Read32(p);
        M.Write64(p, 0);
        return first;
    }
}
