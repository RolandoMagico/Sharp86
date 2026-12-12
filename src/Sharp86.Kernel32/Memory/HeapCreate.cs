using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class HeapCreate
{
    public static uint Call(uint options, uint initial, uint max)
    {
        uint h = E.Space.Allocate(0, 0x1000, true, 0x04, AddressSpace.MEM_PRIVATE, "heap-handle");
        E.Heaps[h] = new Heap(E.Space, "heap" + h.ToString("X"));
        return h;
    }
}
