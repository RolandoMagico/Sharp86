using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetEnvironmentStringsW
{
    public static uint Call()
    {
        var s = string.Concat(EnvLines().Select(l => l + "\0")) + "\0";
        uint p = E.ProcessHeap.Alloc((uint)s.Length * 2);
        M.WriteUtf16(p, s, false);
        return p;
    }
}
