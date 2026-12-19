using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>msvcrt.dll: wide strings.</summary>
public static partial class Msvcrt
{
    public static uint WcstokState;

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint wcscat(uint d, uint s)
    {
        M.WriteUtf16(d + ((uint)M.WcsLen(d) * 2), U(s));
        return d;
    }

    [Export]
    public static int wcscat_s(uint d, uint size, uint s)
    {
        if (M.WcsLen(d) + M.WcsLen(s) + 1 > size)
        {
            return 34;
        }

        wcscat(d, s);
        return 0;
    }

    [Export]
    public static uint wcschr(uint s, uint c)
    {
        for (uint p = s; ; p += 2)
        {
            ushort x = M.Read16(p);
            if (x == (ushort)c)
            {
                return p;
            }

            if (x == 0)
            {
                return 0;
            }
        }
    }

    [Export]
    public static int wcscmp(uint a, uint b) => Math.Sign(string.CompareOrdinal(U(a), U(b)));

    [Export("wcscoll")]
    [Export("_wcscoll_l")]
    public static int wcscoll(uint a, uint b) => wcscmp(a, b);

    [Export]
    public static uint wcscpy(uint d, uint s)
    {
        M.WriteUtf16(d, U(s));
        return d;
    }

    [Export]
    public static int wcscpy_s(uint d, uint size, uint s)
    {
        string t = U(s);
        if (t.Length + 1 > size)
        {
            if (size > 0)
            {
                M.Write16(d, 0);
            }

            return 34;
        }

        M.WriteUtf16(d, t);
        return 0;
    }

    [Export]
    public static uint wcscspn(uint s, uint set)
    {
        string t = U(s), st = U(set);
        uint n = 0;
        while (n < t.Length && !st.Contains(t[(int)n]))
        {
            n++;
        }

        return n;
    }

    [Export]
    public static uint wcslen(uint s) => (uint)M.WcsLen(s);

    [Export]
    public static uint wcsncat(uint d, uint s, uint n)
    {
        string t = U(s);
        if (t.Length > n)
        {
            t = t[..(int)n];
        }

        M.WriteUtf16(d + ((uint)M.WcsLen(d) * 2), t);
        return d;
    }

    [Export]
    public static int wcsncat_s(uint d, uint size, uint s, uint count)
    {
        wcsncat(d, s, count == 0xFFFFFFFF ? size : count);
        return 0;
    }

    [Export]
    public static int wcsncmp(uint a, uint b, uint n) => Math.Sign(string.CompareOrdinal(M.ReadUtf16(a, (int)n), M.ReadUtf16(b, (int)n)));

    [Export]
    public static uint wcsncpy(uint d, uint s, uint n)
    {
        uint i = 0;
        for (; i < n; i++)
        {
            ushort c = M.Read16(s + (i * 2));
            M.Write16(d + (i * 2), c);
            if (c == 0)
            {
                break;
            }
        }

        for (; i < n; i++)
        {
            M.Write16(d + (i * 2), 0);
        }

        return d;
    }

    [Export]
    public static int wcsncpy_s(uint d, uint size, uint s, uint count)
    {
        string t = U(s);
        int n = (int)Math.Min((uint)t.Length, Math.Min(count, size - 1));
        M.WriteUtf16(d, t[..n]);
        return 0;
    }

    [Export]
    public static uint wcsnlen(uint s, uint max)
    {
        uint n = 0;
        while (n < max && M.Read16(s + (n * 2)) != 0)
        {
            n++;
        }

        return n;
    }

    [Export]
    public static uint wcspbrk(uint s, uint set)
    {
        string t = U(s), st = U(set);
        int i = t.IndexOfAny(st.ToCharArray());
        return i < 0 ? 0 : s + ((uint)i * 2);
    }

    [Export]
    public static uint wcsrchr(uint s, uint c)
    {
        uint r = 0;
        for (uint p = s; ; p += 2)
        {
            ushort x = M.Read16(p);
            if (x == (ushort)c)
            {
                r = p;
            }

            if (x == 0)
            {
                return r;
            }
        }
    }

    [Export]
    public static uint wcsspn(uint s, uint set)
    {
        string t = U(s), st = U(set);
        uint n = 0;
        while (n < t.Length && st.Contains(t[(int)n]))
        {
            n++;
        }

        return n;
    }

    [Export]
    public static uint wcsstr(uint h, uint n)
    {
        int i = U(h).IndexOf(U(n), StringComparison.Ordinal);
        return i < 0 ? 0 : h + ((uint)i * 2);
    }

    [Export]
    public static uint wcstok(uint s, uint delim, uint ctx)
    {
        // UCRT signature with context (3rd parameter); msvcrt ignores it
        uint state = ctx != 0 && M.IsMapped(ctx) ? M.Read32(ctx) : WcstokState;
        if (s == 0)
        {
            s = state;
        }

        if (s == 0)
        {
            return 0;
        }

        string d = U(delim);
        while (M.Read16(s) != 0 && d.Contains((char)M.Read16(s)))
        {
            s += 2;
        }

        if (M.Read16(s) == 0)
        {
            state = 0;
        }
        else
        {
            uint e = s;
            while (M.Read16(e) != 0 && !d.Contains((char)M.Read16(e)))
            {
                e += 2;
            }

            if (M.Read16(e) == 0)
            {
                state = 0;
            }
            else
            {
                M.Write16(e, 0);
                state = e + 2;
            }
        }

        if (ctx != 0 && M.IsMapped(ctx))
        {
            M.Write32(ctx, state);
        }
        else
        {
            WcstokState = state;
        }

        return M.Read16(s) == 0 ? 0 : s;
    }

    [Export]
    public static uint wcstok_s(uint s, uint delim, uint ctx) => wcstok(s, delim, ctx);

    [Export]
    public static uint wmemcpy(uint d, uint s, uint n)
    {
        M.Copy(d, s, n * 2);
        return d;
    }

    [Export]
    public static uint wmemmove(uint d, uint s, uint n)
    {
        M.Copy(d, s, n * 2);
        return d;
    }

    [Export]
    public static uint wmemset(uint d, uint c, uint n)
    {
        for (uint i = 0; i < n; i++)
        {
            M.Write16(d + (i * 2), (ushort)c);
        }

        return d;
    }

    [Export("_wcsdup")]
    [Export("wcsdup")]
    public static uint _wcsdup(uint s)
    {
        string t = U(s);
        uint p = malloc((uint)(t.Length + 1) * 2);
        M.WriteUtf16(p, t);
        return p;
    }

    [Export]
    public static uint _wcserror(int e)
    {
        uint b = StaticBuf("wcserror", 256);
        M.WriteUtf16(b, ErrStr(e));
        return b;
    }

    [Export("_wcsicmp")]
    [Export("_wcsicmp_l")]
    [Export("wcsicmp")]
    public static int _wcsicmp(uint a, uint b) => Math.Sign(string.Compare(U(a), U(b), StringComparison.OrdinalIgnoreCase));

    [Export]
    public static int _wcsicoll(uint a, uint b) => _wcsicmp(a, b);

    [Export]
    public static uint _wcslwr(uint s)
    {
        M.WriteUtf16(s, U(s).ToLowerInvariant());
        return s;
    }

    [Export]
    public static int _wcslwr_s(uint s, uint n)
    {
        _wcslwr(s);
        return 0;
    }

    [Export("_wcsnicmp")]
    [Export("_wcsnicmp_l")]
    public static int _wcsnicmp(uint a, uint b, uint n) => Math.Sign(string.Compare(M.ReadUtf16(a, (int)n), M.ReadUtf16(b, (int)n), StringComparison.OrdinalIgnoreCase));

    [Export]
    public static uint _wcsrev(uint s)
    {
        var a = U(s).ToCharArray();
        Array.Reverse(a);
        M.WriteUtf16(s, new string(a));
        return s;
    }

    [Export]
    public static uint _wcsupr(uint s)
    {
        M.WriteUtf16(s, U(s).ToUpperInvariant());
        return s;
    }

    [Export]
    public static int _wcsupr_s(uint s, uint n)
    {
        _wcsupr(s);
        return 0;
    }
}
