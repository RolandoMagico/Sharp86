using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SetErrorMode
{
    public static uint Call(uint mode)
    {
        uint old = E.State.TryGetValue("errmode", out var o) ? (uint)o : 0;
        E.State["errmode"] = mode;
        return old;
    }
}
