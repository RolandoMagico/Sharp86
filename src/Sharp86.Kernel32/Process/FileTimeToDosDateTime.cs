using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class FileTimeToDosDateTime
{
    public static bool Call(uint ft, uint pDate, uint pTime)
    {
        var t = FromFileTime(M.Read64(ft));
        M.Write16(pDate, (ushort)(((t.Year - 1980) << 9) | (t.Month << 5) | t.Day));
        M.Write16(pTime, (ushort)((t.Hour << 11) | (t.Minute << 5) | (t.Second / 2)));
        return true;
    }
}
