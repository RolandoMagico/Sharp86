using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wctomb_s
{
    public static int Call(uint pRet, uint s, uint size, uint wc)
    {
        int r = wctomb.Call(s, wc);
        if (pRet != 0)
            M.Write32(pRet, (uint)r);
        return 0;
    }
}
