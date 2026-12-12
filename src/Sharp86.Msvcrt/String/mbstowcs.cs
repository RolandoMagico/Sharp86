using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class mbstowcs
{
    public static uint Call(uint dst, uint src, uint n)
    {
        string s = A(src);
        if (dst == 0)
            return (uint)s.Length;
        int cnt = (int)Math.Min(n, (uint)s.Length);
        M.WriteUtf16(dst, s[..cnt], cnt < n);
        return (uint)cnt;
    }
}
