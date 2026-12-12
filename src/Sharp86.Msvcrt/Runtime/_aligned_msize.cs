using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _aligned_msize
{
    public static uint Call(uint p, uint align, uint off) => E.ProcessHeap.Size(M.Read32(p - 4)) - (p - M.Read32(p - 4));
}
