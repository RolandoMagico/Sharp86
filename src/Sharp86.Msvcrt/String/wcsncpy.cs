using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wcsncpy
{
    public static uint Call(uint d, uint s, uint n)
    {
        uint i = 0;
        for (; i < n; i++)
        {
            ushort c = M.Read16(s + i * 2);
            M.Write16(d + i * 2, c);
            if (c == 0)
                break;
        }

        for (; i < n; i++)
            M.Write16(d + i * 2, 0);
        return d;
    }
}
