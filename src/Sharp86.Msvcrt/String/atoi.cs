using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class atoi
{
    public static int Call(uint s) => (int)ParseInteger(AnsiAt(s), 10, out _, false, out _);
}
