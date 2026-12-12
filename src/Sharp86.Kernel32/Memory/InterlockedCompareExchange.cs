using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class InterlockedCompareExchange
{
    public static uint Call(uint p, uint exch, uint comp)
    {
        uint o = M.Read32(p);
        if (o == comp)
            M.Write32(p, exch);
        return o;
    }
}
