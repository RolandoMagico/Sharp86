using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SetThreadErrorMode
{
    public static bool Call(uint mode, uint old)
    {
        if (old != 0)
            M.Write32(old, 0);
        return true;
    }
}
