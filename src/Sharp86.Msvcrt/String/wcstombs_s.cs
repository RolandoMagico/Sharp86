using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wcstombs_s
{
    public static int Call(uint pRet, uint dst, uint size, uint src, uint n)
    {
        var b = Emulator.Ansi.GetBytes(U(src));
        int cnt = (int)Math.Min(Math.Min(n, (uint)b.Length), size == 0 ? (uint)b.Length : size - 1);
        if (dst != 0)
        {
            M.Write(dst, b.AsSpan(0, cnt));
            M.Write8(dst + (uint)cnt, 0);
        }

        if (pRet != 0)
            M.Write32(pRet, (uint)cnt + 1);
        return 0;
    }
}
