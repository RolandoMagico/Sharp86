using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetExitCodeProcess
{
    public static bool Call(uint h, uint p)
    {
        M.Write32(p, 259);
        return true;
    }
}
