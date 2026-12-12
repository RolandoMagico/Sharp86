using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[DataExport]
public static class __mb_cur_max
{
    public static uint Call(ApiCall c) => D(O_mbcurmax);
}
