using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class iswctype
{
    public static int Call(uint c, uint mask) => Kernel32.Kernel32Shared.CType1((char)c) & (int)mask;
}
