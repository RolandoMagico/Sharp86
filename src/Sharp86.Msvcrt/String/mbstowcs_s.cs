using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class mbstowcs_s
{
    public static int Call(uint pRet, uint dst, uint size, uint src, uint n)
    {
        string s = A(src);
        int cnt = (int)Math.Min(Math.Min(n, (uint)s.Length), size == 0 ? (uint)s.Length : size - 1);
        if (dst != 0)
            M.WriteUtf16(dst, s[..cnt]);
        if (pRet != 0)
            M.Write32(pRet, (uint)cnt + 1);
        return 0;
    }
}
