using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _endthread
{
    public static void Call() => Kernel32.Kernel32Shared.EndThreadFromCrt(0);
}
