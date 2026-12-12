using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wctob
{
    public static int Call(uint c)
    {
        var b = Emulator.Ansi.GetBytes([(char)c]);
        return b[0] == '?' && c != '?' ? -1 : b[0];
    }
}
