using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class WriteProcessMemory
{
    public static bool Call(uint h, uint dst, uint src, uint n, uint pWritten)
    {
        M.Copy(dst, src, n);
        if (pWritten != 0)
            M.Write32(pWritten, n);
        return true;
    }
}
