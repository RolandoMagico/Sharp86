using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Allocates COM task memory.</summary>
[Dll("ole32.dll")]
public static class CoTaskMemAlloc
{
    public static uint Call(uint size) => E.ProcessHeap.Alloc(Math.Max(size, 1));
}
