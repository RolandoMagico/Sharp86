using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class LocalFree
{
    public static uint Call(uint p) => p == 0 || E.ProcessHeap.Free(p) || OwnerHeap(p)?.Free(p) == true ? 0 : p;
}
