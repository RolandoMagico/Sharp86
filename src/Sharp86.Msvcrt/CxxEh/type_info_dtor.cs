using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

// RTTI: vftable of type_info (data export) and helpers
[Dll("msvcrt.dll", Cdecl = true)]
[Stdcall, Export("??_Gtype_info@@UAEPAXI@Z")]
public static class type_info_dtor
{
    public static uint Call(uint flags) => CPU.R[X86Cpu.ECX];
}
