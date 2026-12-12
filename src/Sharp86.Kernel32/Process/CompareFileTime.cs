using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class CompareFileTime
{
    public static int Call(uint a, uint b) => M.Read64(a).CompareTo(M.Read64(b)) switch
    {
        < 0 => -1,
        > 0 => 1,
        _ => 0
    };
}
