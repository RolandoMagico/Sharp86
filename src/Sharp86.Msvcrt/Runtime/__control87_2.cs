using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class __control87_2
{
    public static int Call(uint value, uint mask, uint px87, uint psse)
    {
        _controlfp.Call(value, mask);
        if (px87 != 0)
            M.Write32(px87, _fpcw);
        if (psse != 0)
            M.Write32(psse, _fpcw);
        return 1;
    }
}
