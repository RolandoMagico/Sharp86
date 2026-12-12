using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wcscat_s
{
    public static int Call(uint d, uint size, uint s)
    {
        if (M.WcsLen(d) + M.WcsLen(s) + 1 > size)
            return 34;
        wcscat.Call(d, s);
        return 0;
    }
}
