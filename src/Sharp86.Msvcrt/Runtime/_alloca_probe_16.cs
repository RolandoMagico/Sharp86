using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_alloca_probe_16"), Export("_alloca_probe_8")]
public static class _alloca_probe_16
{
    public static void Call(ApiCall c)
    {
        uint size = CPU.R[X86Cpu.EAX];
        uint target = (c.ArgBase - size) & ~15u;
        CPU.R[X86Cpu.ESP] = target;
        CPU.Eip = c.ReturnAddress;
        c.ControlTransferred = true;
    }
}
