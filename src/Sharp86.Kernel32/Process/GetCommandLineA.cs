using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetCommandLineA
{
    public static uint Call()
    {
        if (!E.State.TryGetValue("cmdA", out var p))
            E.State["cmdA"] = p = AllocAnsiCp(E.CommandLine);
        return (uint)p;
    }
}
