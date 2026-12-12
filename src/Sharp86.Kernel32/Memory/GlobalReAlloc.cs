using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GlobalReAlloc
{
    public static uint Call(uint p, uint size, uint flags) => E.ProcessHeap.ReAlloc(p, size, (flags & 0x40) != 0);
}
