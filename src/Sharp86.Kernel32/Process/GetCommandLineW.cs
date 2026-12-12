using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetCommandLineW
{
    public static uint Call()
    {
        if (!E.State.TryGetValue("cmdW", out var p))
            E.State["cmdW"] = p = E.AllocUtf16(E.CommandLine);
        return (uint)p;
    }
}
