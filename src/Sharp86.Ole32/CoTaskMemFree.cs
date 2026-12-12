using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Ole32.Ole32Shared;

namespace Sharp86.Ole32;

/// <summary>Frees COM task memory.</summary>
[Dll("ole32.dll")]
public static class CoTaskMemFree
{
    public static void Call(uint p)
    {
        if (p != 0) E.ProcessHeap.Free(p);;
    }
}
