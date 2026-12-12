using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class LocalFileTimeToFileTime
{
    public static bool Call(uint src, uint dst)
    {
        var local = DateTime.SpecifyKind(FileTimeEpoch.AddTicks((long)M.Read64(src)), DateTimeKind.Local);
        M.Write64(dst, ToFileTime(local.ToUniversalTime()));
        return true;
    }
}
