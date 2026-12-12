using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class TlsAlloc
{
    public static uint Call()
    {
        for (uint i = 0; i < 64; i++)
            if (!TlsUsed[i])
            {
                TlsUsed[i] = true;
                M.Write32(E.TebAddr + TlsSlots + i * 4, 0);
                return i;
            }

        return 0xFFFFFFFF;
    }
}
