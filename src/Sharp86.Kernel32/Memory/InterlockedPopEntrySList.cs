using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class InterlockedPopEntrySList
{
    public static uint Call(uint head)
    {
        uint first = M.Read32(head);
        if (first == 0)
            return 0;
        M.Write32(head, M.Read32(first));
        M.Write16(head + 4, (ushort)(M.Read16(head + 4) - 1));
        return first;
    }
}
