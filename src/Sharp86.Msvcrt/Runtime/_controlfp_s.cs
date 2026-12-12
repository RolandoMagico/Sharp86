using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _controlfp_s
{
    public static int Call(uint pCur, uint value, uint mask)
    {
        uint r = _controlfp.Call(value, mask);
        if (pCur != 0)
            M.Write32(pCur, r);
        return 0;
    }
}
