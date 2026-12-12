using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strncat
{
    public static uint Call(uint d, uint s, uint n)
    {
        uint e = d + (uint)M.StrLen(d), i = 0;
        for (; i < n; i++)
        {
            byte b = M.Read8(s + i);
            if (b == 0)
                break;
            M.Write8(e + i, b);
        }

        M.Write8(e + i, 0);
        return d;
    }
}
