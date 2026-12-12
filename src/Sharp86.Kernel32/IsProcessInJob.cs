using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class IsProcessInJob
{
    public static bool Call(uint proc, uint job, uint pResult)
    {
        M.Write32(pResult, 0);
        return true;
    }
}
