using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _aligned_free
{
    public static void Call(uint p)
    {
        if (p != 0)
            E.ProcessHeap.Free(M.Read32(p - 4));
    }
}
