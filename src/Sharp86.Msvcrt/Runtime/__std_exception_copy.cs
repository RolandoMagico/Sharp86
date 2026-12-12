using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class __std_exception_copy
{
    public static void Call(uint from, uint to)
    {
        uint what = M.Read32(from);
        if (M.Read8(from + 4) != 0 && what != 0)
        {
            M.Write32(to, _strdup.Call(what));
            M.Write8(to + 4, 1);
        }
        else
        {
            M.Write32(to, what);
            M.Write8(to + 4, 0);
        }
    }
}
