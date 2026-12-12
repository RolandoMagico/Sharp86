using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetEnvironmentStringsA
{
    public static uint Call()
    {
        var bytes = new List<byte>();
        foreach (var l in EnvLines())
        {
            bytes.AddRange(Emulator.Ansi.GetBytes(l));
            bytes.Add(0);
        }

        bytes.Add(0);
        uint p = E.ProcessHeap.Alloc((uint)bytes.Count);
        M.Write(p, bytes.ToArray());
        return p;
    }
}
