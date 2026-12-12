using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class fputs
{
    public static int Call(uint s, uint f) => FileWrite(f, M.ReadBytes(s, M.StrLen(s))) ? 0 : EOF;
}
