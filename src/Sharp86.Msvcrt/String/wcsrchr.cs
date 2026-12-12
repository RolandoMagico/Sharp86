using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wcsrchr
{
    public static uint Call(uint s, uint c)
    {
        uint r = 0;
        for (uint p = s;; p += 2)
        {
            ushort x = M.Read16(p);
            if (x == (ushort)c)
                r = p;
            if (x == 0)
                return r;
        }
    }
}
