using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _register_onexit_function
{
    public static int Call(uint t, uint fn)
    {
        if (!OnExitTables.TryGetValue(t, out var l))
            OnExitTables[t] = l = [];
        l.Add(fn);
        return 0;
    }
}
