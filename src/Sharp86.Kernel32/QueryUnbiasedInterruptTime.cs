using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class QueryUnbiasedInterruptTime
{
    public static bool Call(uint p)
    {
        M.Write64(p, (ulong)Environment.TickCount64 * 10000);
        return true;
    }
}
