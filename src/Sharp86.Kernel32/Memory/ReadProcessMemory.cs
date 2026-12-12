using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class ReadProcessMemory
{
    public static bool Call(uint h, uint src, uint dst, uint n, uint pRead)
    {
        M.Copy(dst, src, n);
        if (pRead != 0)
            M.Write32(pRead, n);
        return true;
    }
}
