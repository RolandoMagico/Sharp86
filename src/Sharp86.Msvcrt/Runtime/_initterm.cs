using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _initterm
{
    public static void Call(uint begin, uint end)
    {
        for (uint p = begin; p < end; p += 4)
        {
            uint fn = M.Read32(p);
            if (fn != 0 && fn != 0xFFFFFFFF)
                E.CallGuest(fn);
        }
    }
}
