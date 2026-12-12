using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class getenv
{
    public static uint Call(uint name)
    {
        string n = A(name);
        if (!E.Environment.TryGetValue(n, out var v))
            return 0;
        string key = n.ToUpperInvariant() + "=" + v;
        if (!EnvCache.TryGetValue(key, out var p))
            EnvCache[key] = p = Kernel32.Kernel32Shared.AllocAnsiCp(v);
        return p;
    }
}
