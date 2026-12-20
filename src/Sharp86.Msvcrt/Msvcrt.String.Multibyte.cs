using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: multibyte strings and conversions.</content>
public static partial class Msvcrt
{
    [Export]
    public static int mblen(uint s, uint n) => s == 0 ? 0 : M.Read8(s) == 0 ? 0 : 1;

    [Export]
    public static uint mbrtowc(uint pwc, uint s, uint n, uint state) => s == 0 ? 0 : (uint)mbtowc(pwc, s, n);

    [Export]
    public static int mbsinit(uint p) => 1;

    [Export]
    public static uint mbstowcs(uint dst, uint src, uint n)
    {
        string s = A(src);
        if (dst == 0)
        {
            return (uint)s.Length;
        }

        int cnt = (int)Math.Min(n, (uint)s.Length);
        M.WriteUtf16(dst, s[..cnt], cnt < n);
        return (uint)cnt;
    }

    [Export]
    public static int mbstowcs_s(uint pRet, uint dst, uint size, uint src, uint n)
    {
        string s = A(src);
        int cnt = (int)Math.Min(Math.Min(n, (uint)s.Length), size == 0 ? (uint)s.Length : size - 1);
        if (dst != 0)
        {
            M.WriteUtf16(dst, s[..cnt]);
        }

        if (pRet != 0)
        {
            M.Write32(pRet, (uint)cnt + 1);
        }

        return 0;
    }

    [Export]
    public static int mbtowc(uint pwc, uint s, uint n)
    {
        if (s == 0)
        {
            return 0;
        }

        byte b = M.Read8(s);
        if (pwc != 0)
        {
            M.Write16(pwc, Emulator.Ansi.GetString([b])[0]);
        }

        return b == 0 ? 0 : 1;
    }

    [Export]
    public static uint wcrtomb(uint s, uint wc, uint state) => s == 0 ? 1 : (uint)wctomb(s, wc);

    [Export]
    public static uint wcstombs(uint dst, uint src, uint n)
    {
        var b = Emulator.Ansi.GetBytes(U(src));
        if (dst == 0)
        {
            return (uint)b.Length;
        }

        int cnt = (int)Math.Min(n, (uint)b.Length);
        M.Write(dst, b.AsSpan(0, cnt));
        if (cnt < n)
        {
            M.Write8(dst + (uint)cnt, 0);
        }

        return (uint)cnt;
    }

    [Export]
    public static int wcstombs_s(uint pRet, uint dst, uint size, uint src, uint n)
    {
        var b = Emulator.Ansi.GetBytes(U(src));
        int cnt = (int)Math.Min(Math.Min(n, (uint)b.Length), size == 0 ? (uint)b.Length : size - 1);
        if (dst != 0)
        {
            M.Write(dst, b.AsSpan(0, cnt));
            M.Write8(dst + (uint)cnt, 0);
        }

        if (pRet != 0)
        {
            M.Write32(pRet, (uint)cnt + 1);
        }

        return 0;
    }

    [Export]
    public static int wctomb(uint s, uint wc)
    {
        if (s == 0)
        {
            return 0;
        }

        M.Write8(s, Emulator.Ansi.GetBytes([(char)wc])[0]);
        return 1;
    }

    [Export]
    public static int wctomb_s(uint pRet, uint s, uint size, uint wc)
    {
        int r = wctomb(s, wc);
        if (pRet != 0)
        {
            M.Write32(pRet, (uint)r);
        }

        return 0;
    }

    [Export]
    public static uint _mbschr(uint s, uint c) => strchr(s, (int)c);

    [Export]
    public static int _mbscmp(uint a, uint b) => strcmp(a, b);

    [Export]
    public static uint _mbscpy(uint d, uint s) => strcpy(d, s);

    [Export]
    public static uint _mbsdec(uint start, uint p) => p > start ? p - 1 : 0;

    [Export]
    public static int _mbsicmp(uint a, uint b) => _stricmp(a, b);

    [Export]
    public static uint _mbsinc(uint p) => p + 1;

    [Export]
    public static uint _mbslen(uint s) => (uint)M.StrLen(s);

    [Export]
    public static uint _mbsrchr(uint s, uint c) => strrchr(s, (int)c);

    [Export]
    public static uint _mbsstr(uint a, uint b) => strstr(a, b);
}
