using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _initialize_onexit_table
{
    public static int Call(uint t)
    {
        M.Fill(t, 0, 12);
        OnExitTables[t] = [];
        return 0;
    }
}
