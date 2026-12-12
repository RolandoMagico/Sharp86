using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SystemTimeToFileTime
{
    public static bool Call(uint st, uint ft)
    {
        M.Write64(ft, (ulong)(ReadSystemTime(st, DateTimeKind.Utc) - FileTimeEpoch).Ticks);
        return true;
    }
}
