using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _amsg_exit
{
    public static void Call(int n)
    {
        E.Console.WriteText(true, $"\nruntime error R60{n:00}\n");
        throw new ProcessExitException(255);
    }
}
