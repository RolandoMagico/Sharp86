using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class InterlockedIncrement
{
    public static int Call(uint p)
    {
        int v = (int)M.Read32(p) + 1;
        M.Write32(p, (uint)v);
        return v;
    }
}
