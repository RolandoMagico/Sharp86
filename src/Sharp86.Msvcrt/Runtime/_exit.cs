using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_exit"), Export("_Exit")]
public static class _exit
{
    public static void Call(int code)
    {
        fflush.Call(0);
        throw new ProcessExitException(code);
    }
}
