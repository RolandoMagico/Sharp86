using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _memccpy
{
    public static uint Call(uint d, uint s, int c, uint n)
    {
        for (uint i = 0; i < n; i++)
        {
            byte b = M.Read8(s + i);
            M.Write8(d + i, b);
            if (b == (byte)c)
                return d + i + 1;
        }

        return 0;
    }
}
