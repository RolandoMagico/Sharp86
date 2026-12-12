using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("?set_unexpected@@YAP6AXXZP6AXXZ@Z")]
public static class set_unexpected
{
    public static uint Call(uint fn) => 0;
}
