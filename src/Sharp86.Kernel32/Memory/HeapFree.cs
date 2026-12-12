using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class HeapFree
{
    public static bool Call(uint h, uint flags, uint p)
    {
        if (p == 0)
            return true;
        var heap = HeapOf(h);
        if (heap.Free(p))
            return true;
        var owner = OwnerHeap(p);
        if (owner != null)
            return owner.Free(p);
        if (E.Options.Trace)
            E.Log($"[heap] HeapFree: unknown pointer 0x{p:X8}");
        return FailB(ERROR_INVALID_PARAMETER);
    }
}
