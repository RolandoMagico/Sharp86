using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class FlsGetValue
{
    public static uint Call(uint i)
    {
        E.LastError = 0;
        return i < Fls.Count ? Fls[(int)i] : Fail(ERROR_INVALID_PARAMETER);
    }
}
