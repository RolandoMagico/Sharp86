using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("__std_type_info_name")]
public static class __std_type_info_name
{
    public static uint Call(uint data, uint list) => M.Read32(data) != 0 ? M.Read32(data) : data + 4;
}
