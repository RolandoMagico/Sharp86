using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class HeapReAlloc
{
    public static uint Call(uint h, uint flags, uint p, uint size)
    {
        var heap = OwnerHeap(p) ?? HeapOf(h);
        if ((flags & 0x10) != 0 && heap.Size(p) < size)
            return Fail(ERROR_NOT_ENOUGH_MEMORY); // REALLOC_IN_PLACE_ONLY
        return heap.ReAlloc(p, size, (flags & 8) != 0);
    }
}
