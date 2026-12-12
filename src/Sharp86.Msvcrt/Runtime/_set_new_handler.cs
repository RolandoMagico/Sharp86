using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("?_set_new_handler@@YAP6AHI@ZP6AHI@Z@Z")]
public static class _set_new_handler
{
    public static uint Call(uint fn) => 0;
}
