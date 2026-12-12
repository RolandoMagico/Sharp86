using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _beginthread
{
    public static uint Call(uint start, uint stack, uint arg) => Kernel32.Kernel32Shared.StartThread(start, arg, 0, 0, false);
}
