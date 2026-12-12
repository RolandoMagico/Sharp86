using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class abort
{
    public static void Call()
    {
        E.Console.Flush();
        E.Console.WriteText(true, "\nabnormal program termination\n");
        throw new ProcessExitException(3);
    }
}
