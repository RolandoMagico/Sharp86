using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetProcessHeaps
{
    public static uint Call(uint n, uint p)
    {
        var hs = E.Heaps.Keys.ToList();
        for (int i = 0; i < Math.Min(n, hs.Count); i++)
            M.Write32(p + (uint)i * 4, hs[i]);
        return (uint)hs.Count;
    }
}
