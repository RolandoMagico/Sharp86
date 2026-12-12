using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _aligned_realloc
{
    public static uint Call(uint p, uint size, uint align)
    {
        if (p == 0)
            return _aligned_malloc.Call(size, align);
        uint n = _aligned_malloc.Call(size, align);
        uint raw = M.Read32(p - 4);
        uint old = E.ProcessHeap.Size(raw) - (p - raw);
        M.Copy(n, p, Math.Min(old, size));
        _aligned_free.Call(p);
        return n;
    }
}
