using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class free
{
    public static void Call(uint p)
    {
        if (p != 0 && !E.ProcessHeap.Free(p))
            Kernel32.Kernel32Shared.OwnerHeap(p)?.Free(p);
    }
}
