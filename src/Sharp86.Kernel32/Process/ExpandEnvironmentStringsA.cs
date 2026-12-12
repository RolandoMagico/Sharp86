using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class ExpandEnvironmentStringsA
{
    public static uint Call(uint src, uint dst, uint size)
    {
        string r = ExpandEnv(A(src));
        uint need = (uint)Emulator.Ansi.GetByteCount(r) + 1;
        if (dst != 0 && size >= need)
            OutA(r, dst, size);
        return need;
    }
}
