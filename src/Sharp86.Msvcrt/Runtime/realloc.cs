using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class realloc
{
    public static uint Call(uint p, uint size)
    {
        if (p != 0 && size == 0)
        {
            free.Call(p);
            return 0;
        }

        return E.ProcessHeap.ReAlloc(p, size);
    }
}
