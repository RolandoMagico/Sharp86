using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class __std_exception_destroy
{
    public static void Call(uint p)
    {
        if (M.Read8(p + 4) != 0)
            free.Call(M.Read32(p));
        M.Write32(p, 0);
        M.Write8(p + 4, 0);
    }
}
