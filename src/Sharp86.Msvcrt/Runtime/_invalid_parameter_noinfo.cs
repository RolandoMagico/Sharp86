using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_invalid_parameter_noinfo"), Export("_invalid_parameter_noinfo_noreturn")]
public static class _invalid_parameter_noinfo
{
    public static void Call(ApiCall c)
    {
        E.Log($"sharp86: invalid parameter passed to a CRT function (caller 0x{c.ReturnAddress:X8}).");
        throw new ProcessExitException(unchecked((int)0xC0000417));
    }
}
