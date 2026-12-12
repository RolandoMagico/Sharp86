using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class __std_type_info_compare
{
    public static int Call(uint a, uint b) => a == b ? 0 : strcmp.Call(a + 5, b + 5);
}
