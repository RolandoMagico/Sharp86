using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Stdcall]
public static class _CxxThrowException
{
    public static void Call(ApiCall c, uint obj, uint throwInfo)
    {
        CPU.R[X86Cpu.ESP] = c.ArgBase + 8;
        CPU.Eip = c.ReturnAddress;
        E.RaiseException(0xE06D7363, 1, c.ReturnAddress, [0x19930520, obj, throwInfo], "C++ exception (throw) – no matching catch block found");
        c.ControlTransferred = true;
    }
}
