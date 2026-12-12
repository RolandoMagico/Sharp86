using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _statusfp2
{
    public static void Call(uint a, uint b)
    {
        if (a != 0)
            M.Write32(a, 0);
        if (b != 0)
            M.Write32(b, 0);
    }
}
