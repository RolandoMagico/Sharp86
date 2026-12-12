using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strpbrk
{
    public static uint Call(uint s, uint set)
    {
        var st = M.ReadBytes(set, M.StrLen(set));
        for (uint p = s;; p++)
        {
            byte b = M.Read8(p);
            if (b == 0)
                return 0;
            if (Array.IndexOf(st, b) >= 0)
                return p;
        }
    }
}
