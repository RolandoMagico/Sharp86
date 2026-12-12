using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_stricmp"), Export("_strcmpi"), Export("stricmp"), Export("strcmpi"), Export("_stricmp_l")]
public static class _stricmp
{
    public static int Call(uint a, uint b)
    {
        for (uint i = 0;; i++)
        {
            int x = ToLowerC(M.Read8(a + i)), y = ToLowerC(M.Read8(b + i));
            if (x != y)
                return x - y;
            if (x == 0)
                return 0;
        }
    }
}
