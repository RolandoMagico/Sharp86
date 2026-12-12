using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class longjmp
{
    public static void Call(ApiCall c, uint buf, int val)
    {
        CPU.R[X86Cpu.EBP] = M.Read32(buf);
        CPU.R[X86Cpu.EBX] = M.Read32(buf + 4);
        CPU.R[X86Cpu.EDI] = M.Read32(buf + 8);
        CPU.R[X86Cpu.ESI] = M.Read32(buf + 12);
        CPU.R[X86Cpu.ESP] = M.Read32(buf + 16);
        CPU.Eip = M.Read32(buf + 20);
        uint reg = M.Read32(buf + 24);
        if (reg != 0)
            M.Write32(E.TebAddr, reg);
        CPU.R[X86Cpu.EAX] = val == 0 ? 1u : (uint)val;
        c.ControlTransferred = true;
    }
}
