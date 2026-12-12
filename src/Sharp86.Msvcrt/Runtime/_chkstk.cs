using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

// _chkstk/_alloca_probe: EAX = size; reserves stack for the caller
[Dll("msvcrt.dll", Cdecl = true)]
[Export("_chkstk"), Export("_alloca_probe")]
public static class _chkstk
{
    public static void Call(ApiCall c)
    {
        uint size = CPU.R[X86Cpu.EAX];
        CPU.R[X86Cpu.ESP] = c.ArgBase - size;
        CPU.Eip = c.ReturnAddress;
        c.ControlTransferred = true;
    }
}
