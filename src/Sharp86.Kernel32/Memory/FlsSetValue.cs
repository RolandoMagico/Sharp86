using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class FlsSetValue
{
    public static bool Call(uint i, uint v)
    {
        if (i >= Fls.Count)
            return FailB(ERROR_INVALID_PARAMETER);
        Fls[(int)i] = v;
        return true;
    }
}
