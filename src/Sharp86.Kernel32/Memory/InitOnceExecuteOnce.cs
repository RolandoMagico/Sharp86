using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class InitOnceExecuteOnce
{
    public static bool Call(uint once, uint fn, uint param, uint ctx)
    {
        if (M.Read32(once) == 2)
            return true;
        uint ok = E.CallGuest(fn, once, param, ctx);
        if (ok != 0)
            M.Write32(once, 2);
        return ok != 0;
    }
}
