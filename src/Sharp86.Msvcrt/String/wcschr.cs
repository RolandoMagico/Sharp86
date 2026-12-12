using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wcschr
{
    public static uint Call(uint s, uint c)
    {
        for (uint p = s;; p += 2)
        {
            ushort x = M.Read16(p);
            if (x == (ushort)c)
                return p;
            if (x == 0)
                return 0;
        }
    }
}
