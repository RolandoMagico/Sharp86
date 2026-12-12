using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _invalid_parameter
{
    public static void Call(uint expr, uint func, uint file, uint line, uint res) => _invalid_parameter_noinfo.Call(null !);
}
