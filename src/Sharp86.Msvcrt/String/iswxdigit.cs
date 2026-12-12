using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class iswxdigit
{
    public static int Call(uint c) => char.IsAsciiHexDigit((char)c) ? 0x80 : 0;
}
