using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class mbtowc
{
    public static int Call(uint pwc, uint s, uint n)
    {
        if (s == 0)
            return 0;
        byte b = M.Read8(s);
        if (pwc != 0)
            M.Write16(pwc, Emulator.Ansi.GetString([b])[0]);
        return b == 0 ? 0 : 1;
    }
}
