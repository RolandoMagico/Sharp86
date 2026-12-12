using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class ExpandEnvironmentStringsW
{
    public static uint Call(uint src, uint dst, uint size)
    {
        string r = ExpandEnv(U(src));
        uint need = (uint)r.Length + 1;
        if (dst != 0 && size >= need)
            M.WriteUtf16(dst, r);
        return need;
    }
}
