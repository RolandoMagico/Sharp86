using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _strupr
{
    public static uint Call(uint s)
    {
        for (uint p = s;; p++)
        {
            byte b = M.Read8(p);
            if (b == 0)
                return s;
            M.Write8(p, (byte)ToUpperC(b));
        }
    }
}
