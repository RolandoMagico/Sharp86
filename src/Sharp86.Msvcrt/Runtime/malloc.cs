using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class malloc
{
    public static uint Call(uint size)
    {
        uint p = E.ProcessHeap.Alloc(size);
        if (p == 0)
            SetErrno(12);
        return p;
    }
}
