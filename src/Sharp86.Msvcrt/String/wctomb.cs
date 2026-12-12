using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wctomb
{
    public static int Call(uint s, uint wc)
    {
        if (s == 0)
            return 0;
        M.Write8(s, Emulator.Ansi.GetBytes([(char)wc])[0]);
        return 1;
    }
}
