using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class memchr
{
    public static uint Call(uint p, int c, uint n)
    {
        for (uint i = 0; i < n; i++)
            if (M.Read8(p + i) == (byte)c)
                return p + i;
        return 0;
    }
}
