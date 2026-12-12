using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _execute_onexit_table
{
    public static int Call(uint t)
    {
        if (!OnExitTables.Remove(t, out var l))
            return 0;
        for (int i = l.Count - 1; i >= 0; i--)
            E.CallGuest(l[i]);
        return 0;
    }
}
