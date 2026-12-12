using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strrchr
{
    public static uint Call(uint s, int c)
    {
        uint r = 0;
        for (uint p = s;; p++)
        {
            byte b = M.Read8(p);
            if (b == (byte)c)
                r = p;
            if (b == 0)
                return r;
        }
    }
}
