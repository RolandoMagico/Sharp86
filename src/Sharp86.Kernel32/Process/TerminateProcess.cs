using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class TerminateProcess
{
    public static bool Call(uint hProcess, uint code)
    {
        if (hProcess == 0xFFFFFFFF)
            throw new ProcessExitException((int)code);
        return FailB(ERROR_ACCESS_DENIED);
    }
}
