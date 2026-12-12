using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class FileTimeToLocalFileTime
{
    public static bool Call(uint src, uint dst)
    {
        var utc = FromFileTime(M.Read64(src));
        M.Write64(dst, (ulong)(utc.ToLocalTime() - DateTime.SpecifyKind(FileTimeEpoch, DateTimeKind.Unspecified)).Ticks);
        return true;
    }
}
