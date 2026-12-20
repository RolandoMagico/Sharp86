using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: searching and splitting narrow strings.</content>
public static partial class Msvcrt
{
    public static uint StrtokState;

    public static uint StrTok(uint s, uint delim, ref uint state)
    {
        if (s == 0)
        {
            s = state;
        }

        if (s == 0)
        {
            return 0;
        }

        s += strspn(s, delim);
        if (M.Read8(s) == 0)
        {
            state = 0;
            return 0;
        }

        uint end = s + strcspn(s, delim);
        if (M.Read8(end) == 0)
        {
            state = 0;
        }
        else
        {
            M.Write8(end, 0);
            state = end + 1;
        }

        return s;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint strchr(uint s, int c)
    {
        for (uint p = s; ; p++)
        {
            byte b = M.Read8(p);
            if (b == (byte)c)
            {
                return p;
            }

            if (b == 0)
            {
                return 0;
            }
        }
    }

    [Export]
    public static uint strcspn(uint s, uint set)
    {
        var st = M.ReadBytes(set, M.StrLen(set));
        uint n = 0;
        while (true)
        {
            byte b = M.Read8(s + n);
            if (b == 0 || Array.IndexOf(st, b) >= 0)
            {
                return n;
            }

            n++;
        }
    }

    [Export]
    public static uint strpbrk(uint s, uint set)
    {
        var st = M.ReadBytes(set, M.StrLen(set));
        for (uint p = s; ; p++)
        {
            byte b = M.Read8(p);
            if (b == 0)
            {
                return 0;
            }

            if (Array.IndexOf(st, b) >= 0)
            {
                return p;
            }
        }
    }

    [Export]
    public static uint strrchr(uint s, int c)
    {
        uint r = 0;
        for (uint p = s; ; p++)
        {
            byte b = M.Read8(p);
            if (b == (byte)c)
            {
                r = p;
            }

            if (b == 0)
            {
                return r;
            }
        }
    }

    [Export]
    public static uint strspn(uint s, uint set)
    {
        var st = M.ReadBytes(set, M.StrLen(set));
        uint n = 0;
        while (true)
        {
            byte b = M.Read8(s + n);
            if (b == 0 || Array.IndexOf(st, b) < 0)
            {
                return n;
            }

            n++;
        }
    }

    [Export]
    public static uint strstr(uint h, uint n)
    {
        var hs = M.ReadBytes(h, M.StrLen(h));
        var ns = M.ReadBytes(n, M.StrLen(n));
        int i = hs.AsSpan().IndexOf(ns);
        return i < 0 ? 0 : h + (uint)i;
    }

    [Export]
    public static uint strtok(uint s, uint delim) => StrTok(s, delim, ref StrtokState);

    [Export]
    public static uint strtok_s(uint s, uint delim, uint ctx)
    {
        uint st = M.Read32(ctx);
        uint r = StrTok(s, delim, ref st);
        M.Write32(ctx, st);
        return r;
    }
}
