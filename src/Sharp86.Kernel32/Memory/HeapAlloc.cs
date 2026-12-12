using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class HeapAlloc
{
    public static uint Call(uint h, uint flags, uint size)
    {
        uint p = HeapOf(h).Alloc(size, (flags & 8) != 0);
        if (p == 0)
            E.LastError = ERROR_NOT_ENOUGH_MEMORY;
        return p;
    }
}
