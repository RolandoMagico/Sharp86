using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class DosDateTimeToFileTime
{
    public static bool Call(uint date, uint time, uint ft)
    {
        date &= 0xFFFF;
        time &= 0xFFFF;
        var t = new DateTime(1980 + (int)(date >> 9), Math.Max(1, (int)((date >> 5) & 15)), Math.Max(1, (int)(date & 31)), (int)(time >> 11), (int)((time >> 5) & 63), (int)(time & 31) * 2, DateTimeKind.Utc);
        M.Write64(ft, ToFileTime(t));
        return true;
    }
}
