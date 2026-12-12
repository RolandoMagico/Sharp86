using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class FlsAlloc
{
    public static uint Call(uint callback)
    {
        Fls.Add(0);
        return (uint)Fls.Count - 1;
    }
}
