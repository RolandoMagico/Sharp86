using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class fputc
{
    public static int Call(int c, uint f) => FileWrite(f, [(byte)c]) ? c & 0xFF : EOF;
}
