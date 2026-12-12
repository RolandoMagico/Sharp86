using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_strdup"), Export("strdup")]
public static class _strdup
{
    public static uint Call(uint s)
    {
        if (s == 0)
            return 0;
        int n = M.StrLen(s);
        uint p = malloc.Call((uint)n + 1);
        M.Copy(p, s, (uint)n + 1);
        return p;
    }
}
