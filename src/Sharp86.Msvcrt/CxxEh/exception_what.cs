using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("?what@exception@@UBEPBDXZ")]
public static class exception_what
{
    public static uint Call()
    {
        uint p = M.Read32(CPU.R[X86Cpu.ECX] + 4);
        return p != 0 ? p : StaticBuf("unk-exc", 32);
    }
}
