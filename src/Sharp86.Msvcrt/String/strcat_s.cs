using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strcat_s
{
    public static int Call(uint d, uint size, uint s)
    {
        int n = M.StrLen(d) + M.StrLen(s);
        if (n + 1 > size)
            return 34;
        strcat.Call(d, s);
        return 0;
    }
}
