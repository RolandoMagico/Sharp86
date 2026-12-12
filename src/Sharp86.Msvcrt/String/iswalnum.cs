using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class iswalnum
{
    public static int Call(uint c) => char.IsLetterOrDigit((char)c) ? 0x107 : 0;
}
