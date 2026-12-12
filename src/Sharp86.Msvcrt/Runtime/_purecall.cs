using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _purecall
{
    public static void Call()
    {
        E.Console.WriteText(true, "\nR6025 - pure virtual function call\n");
        throw new ProcessExitException(255);
    }
}
