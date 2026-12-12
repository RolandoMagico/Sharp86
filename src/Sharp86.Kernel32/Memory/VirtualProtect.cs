using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class VirtualProtect
{
    public static bool Call(uint addr, uint size, uint prot, uint pOld)
    {
        var r = E.Space.Find(addr);
        if (pOld != 0)
            M.Write32(pOld, r?.Protect ?? 0x40);
        if (r != null)
            r.Protect = prot;
        return true;
    }
}
