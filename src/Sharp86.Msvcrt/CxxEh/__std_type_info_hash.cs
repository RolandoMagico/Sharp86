using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class __std_type_info_hash
{
    public static uint Call(uint a)
    {
        uint h = 2166136261;
        for (uint p = a + 5; M.Read8(p) != 0; p++)
            h = (h ^ M.Read8(p)) * 16777619;
        return h;
    }
}
