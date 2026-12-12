using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class ExitThread
{
    public static void Call(uint code)
    {
        if (_threadDepth > 0)
            throw new ThreadExit(code);
        throw new ProcessExitException((int)code);
    }
}
