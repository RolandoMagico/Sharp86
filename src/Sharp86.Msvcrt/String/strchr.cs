using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strchr
{
    public static uint Call(uint s, int c)
    {
        for (uint p = s;; p++)
        {
            byte b = M.Read8(p);
            if (b == (byte)c)
                return p;
            if (b == 0)
                return 0;
        }
    }
}
