using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strnlen
{
    public static uint Call(uint s, uint max)
    {
        uint n = 0;
        while (n < max && M.Read8(s + n) != 0)
            n++;
        return n;
    }
}
