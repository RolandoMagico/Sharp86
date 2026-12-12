using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class InterlockedExchangeAdd
{
    public static uint Call(uint p, uint v)
    {
        uint o = M.Read32(p);
        M.Write32(p, o + v);
        return o;
    }
}
