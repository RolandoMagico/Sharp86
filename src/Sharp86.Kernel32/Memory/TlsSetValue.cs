using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class TlsSetValue
{
    public static bool Call(uint i, uint v)
    {
        if (i >= 64)
            return FailB(ERROR_INVALID_PARAMETER);
        M.Write32(E.TebAddr + TlsSlots + i * 4, v);
        return true;
    }
}
