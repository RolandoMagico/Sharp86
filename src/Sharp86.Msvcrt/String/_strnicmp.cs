using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_strnicmp"), Export("strnicmp"), Export("_strnicmp_l")]
public static class _strnicmp
{
    public static int Call(uint a, uint b, uint n)
    {
        for (uint i = 0; i < n; i++)
        {
            int x = ToLowerC(M.Read8(a + i)), y = ToLowerC(M.Read8(b + i));
            if (x != y)
                return x - y;
            if (x == 0)
                return 0;
        }

        return 0;
    }
}
