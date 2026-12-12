using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class CheckRemoteDebuggerPresent
{
    public static bool Call(uint h, uint pb)
    {
        M.Write32(pb, 0);
        return true;
    }
}
