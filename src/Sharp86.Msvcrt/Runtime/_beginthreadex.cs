using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _beginthreadex
{
    public static uint Call(uint sa, uint stack, uint start, uint arg, uint flags, uint pId) => Kernel32.Kernel32Shared.StartThread(start, arg, flags, pId, true);
}
