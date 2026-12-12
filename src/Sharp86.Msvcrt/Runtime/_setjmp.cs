using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_setjmp"), Export("_setjmp3"), Export("setjmp")]
public static class _setjmp
{
    public static int Call(ApiCall c, uint buf)
    {
        M.Write32(buf, CPU.R[X86Cpu.EBP]);
        M.Write32(buf + 4, CPU.R[X86Cpu.EBX]);
        M.Write32(buf + 8, CPU.R[X86Cpu.EDI]);
        M.Write32(buf + 12, CPU.R[X86Cpu.ESI]);
        M.Write32(buf + 16, c.ArgBase);
        M.Write32(buf + 20, c.ReturnAddress);
        M.Write32(buf + 24, M.Read32(E.TebAddr));
        M.Write32(buf + 28, 0xFFFFFFFF);
        M.Write32(buf + 32, 0x56433230);
        M.Write32(buf + 36, 0);
        return 0;
    }
}
