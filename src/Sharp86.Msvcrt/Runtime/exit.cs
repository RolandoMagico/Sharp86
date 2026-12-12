using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class exit
{
    public static void Call(int code)
    {
        E.RunAtExit();
        foreach (var t in OnExitTables.Keys.ToList())
            _execute_onexit_table.Call(t);
        fflush.Call(0);
        throw new ProcessExitException(code);
    }
}
