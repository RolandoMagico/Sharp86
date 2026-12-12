using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wcstombs
{
    public static uint Call(uint dst, uint src, uint n)
    {
        var b = Emulator.Ansi.GetBytes(U(src));
        if (dst == 0)
            return (uint)b.Length;
        int cnt = (int)Math.Min(n, (uint)b.Length);
        M.Write(dst, b.AsSpan(0, cnt));
        if (cnt < n)
            M.Write8(dst + (uint)cnt, 0);
        return (uint)cnt;
    }
}
