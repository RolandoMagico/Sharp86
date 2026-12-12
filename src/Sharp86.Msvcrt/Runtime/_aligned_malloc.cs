using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _aligned_malloc
{
    public static uint Call(uint size, uint align)
    {
        if (align < 4)
            align = 4;
        uint raw = E.ProcessHeap.Alloc(size + align + 4);
        if (raw == 0)
            return 0;
        uint p = (raw + 4 + align - 1) & ~(align - 1);
        M.Write32(p - 4, raw);
        return p;
    }
}
