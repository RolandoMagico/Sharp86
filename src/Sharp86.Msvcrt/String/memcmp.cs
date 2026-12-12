using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class memcmp
{
    public static int Call(uint a, uint b, uint n)
    {
        for (uint i = 0; i < n; i++)
        {
            int x = M.Read8(a + i), y = M.Read8(b + i);
            if (x != y)
                return x - y;
        }

        return 0;
    }
}
