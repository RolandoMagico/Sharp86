using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _expand
{
    public static uint Call(uint p, uint size) => E.ProcessHeap.Size(p) >= size ? p : 0;
}
