using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strcspn
{
    public static uint Call(uint s, uint set)
    {
        var st = M.ReadBytes(set, M.StrLen(set));
        uint n = 0;
        while (true)
        {
            byte b = M.Read8(s + n);
            if (b == 0 || Array.IndexOf(st, b) >= 0)
                return n;
            n++;
        }
    }
}
