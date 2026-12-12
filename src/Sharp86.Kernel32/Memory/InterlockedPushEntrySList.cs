using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class InterlockedPushEntrySList
{
    public static uint Call(uint head, uint entry)
    {
        uint first = M.Read32(head);
        M.Write32(entry, first);
        M.Write32(head, entry);
        M.Write16(head + 4, (ushort)(M.Read16(head + 4) + 1));
        return first;
    }
}
