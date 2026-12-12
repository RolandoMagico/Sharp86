using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class TlsGetValue
{
    public static uint Call(uint i)
    {
        if (i >= 64)
            return Fail(ERROR_INVALID_PARAMETER);
        E.LastError = 0;
        return M.Read32(E.TebAddr + TlsSlots + i * 4);
    }
}
