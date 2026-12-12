using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strcmp
{
    public static int Call(uint a, uint b)
    {
        for (uint i = 0;; i++)
        {
            int x = M.Read8(a + i), y = M.Read8(b + i);
            if (x != y)
                return x < y ? -1 : 1;
            if (x == 0)
                return 0;
        }
    }
}
