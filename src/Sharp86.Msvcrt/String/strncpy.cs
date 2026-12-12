using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strncpy
{
    public static uint Call(uint d, uint s, uint n)
    {
        uint i = 0;
        for (; i < n; i++)
        {
            byte b = M.Read8(s + i);
            M.Write8(d + i, b);
            if (b == 0)
                break;
        }

        for (; i < n; i++)
            M.Write8(d + i, 0);
        return d;
    }
}
