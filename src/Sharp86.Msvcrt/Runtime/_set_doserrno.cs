using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _set_doserrno
{
    public static int Call(uint v)
    {
        M.Write32(D(O_doserrno), v);
        return 0;
    }
}
