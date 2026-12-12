using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

// _EH_prolog (old MSVC versions): sets up a C++ EH frame
[Dll("msvcrt.dll", Cdecl = true)]
public static class _EH_prolog
{
    public static void Call(ApiCall c)
    {
        uint ret = c.ReturnAddress;
        uint esp = c.ArgBase - 4; // points to the return address
        CPU.R[X86Cpu.ESP] = esp;
        CPU.Push32(0xFFFFFFFF);
        CPU.Push32(CPU.R[X86Cpu.EAX]);
        CPU.Push32(M.Read32(E.TebAddr));
        M.Write32(E.TebAddr, CPU.R[X86Cpu.ESP]);
        M.Write32(CPU.R[X86Cpu.ESP] + 12, CPU.R[X86Cpu.EBP]);
        CPU.R[X86Cpu.EBP] = CPU.R[X86Cpu.ESP] + 12;
        CPU.Eip = ret;
        c.ControlTransferred = true;
    }
}
