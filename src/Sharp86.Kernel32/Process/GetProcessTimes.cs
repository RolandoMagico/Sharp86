using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetProcessTimes
{
    public static bool Call(uint h, uint create, uint exit, uint kernel, uint user)
    {
        var start = Process.GetCurrentProcess().StartTime.ToUniversalTime();
        M.Write64(create, ToFileTime(start));
        M.Write64(exit, 0);
        M.Write64(kernel, 0);
        M.Write64(user, (ulong)Uptime.Elapsed.Ticks);
        return true;
    }
}
