using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Resizes COM task memory.</summary>
[Dll("ole32.dll")]
public static class CoTaskMemRealloc
{
    public static uint Call(uint p, uint size) => p == 0 ? E.ProcessHeap.Alloc(Math.Max(size, 1)) : E.ProcessHeap.ReAlloc(p, Math.Max(size, 1));
}
