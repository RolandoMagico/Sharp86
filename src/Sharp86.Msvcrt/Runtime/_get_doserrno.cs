using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _get_doserrno
{
    public static int Call(uint p)
    {
        M.Write32(p, M.Read32(D(O_doserrno)));
        return 0;
    }
}
