using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: narrow strings.</content>
public static partial class Msvcrt
{
    public static uint StaticBuf(string key, uint size)
    {
        if (!E.State.TryGetValue("crtbuf:" + key, out var p))
        {
            E.State["crtbuf:" + key] = p = E.ProcessHeap.Alloc(size, true);
        }

        return (uint)p;
    }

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

    public static readonly string[] ErrStrings = ["No error", "Operation not permitted", "No such file or directory", "No such process", "Interrupted function call", "Input/output error", "No such device or address", "Arg list too long", "Exec format error", "Bad file descriptor", "No child processes", "Resource temporarily unavailable", "Not enough space", "Permission denied", "Bad address", "Unknown error", "Resource device", "File exists", "Improper link", "No such device", "Not a directory", "Is a directory", "Invalid argument", "Too many open files in system", "Too many open files", "Inappropriate I/O control operation", "Unknown error", "File too large", "No space left on device", "Invalid seek", "Read-only file system", "Too many links", "Broken pipe", "Domain error", "Result too large", "Unknown error", "Resource deadlock avoided", "Unknown error", "Filename too long", "No locks available", "Function not implemented", "Directory not empty", "Illegal byte sequence"];

    public static string ErrStr(int e) => e >= 0 && e < ErrStrings.Length ? ErrStrings[e] : "Unknown error";

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static void perror(uint msg)
    {
        string m = msg != 0 && M.Read8(msg) != 0 ? A(msg) + ": " : string.Empty;
        E.Console.WriteText(true, m + ErrStr(GetErrno()) + "\n");
    }

    [Export]
    public static uint strcat(uint d, uint s)
    {
        strcpy(d + (uint)M.StrLen(d), s);
        return d;
    }

    [Export]
    public static int strcat_s(uint d, uint size, uint s)
    {
        int n = M.StrLen(d) + M.StrLen(s);
        if (n + 1 > size)
        {
            return 34;
        }

        strcat(d, s);
        return 0;
    }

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
    public static int strcmp(uint a, uint b)
    {
        for (uint i = 0; ; i++)
        {
            int x = M.Read8(a + i), y = M.Read8(b + i);
            if (x != y)
            {
                return x < y ? -1 : 1;
            }

            if (x == 0)
            {
                return 0;
            }
        }
    }

    [Export("strcoll")]
    [Export("_strcoll_l")]
    public static int strcoll(uint a, uint b) => strcmp(a, b);

    [Export]
    public static uint strcpy(uint d, uint s)
    {
        M.Write(d, M.ReadBytes(s, M.StrLen(s) + 1));
        return d;
    }

    [Export]
    public static int strcpy_s(uint d, uint size, uint s)
    {
        int n = M.StrLen(s);
        if (n + 1 > size)
        {
            if (size > 0)
            {
                M.Write8(d, 0);
            }

            return 34;
        }

        strcpy(d, s);
        return 0;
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
    public static uint strerror(int e)
    {
        uint b = StaticBuf("strerror", 128);
        E.WriteAnsiString(b, ErrStr(e));
        return b;
    }

    [Export]
    public static int strerror_s(uint buf, uint size, int e)
    {
        OutA(ErrStr(e), buf, size);
        return 0;
    }

    [Export]
    public static uint strlen(uint s) => (uint)M.StrLen(s);

    [Export]
    public static uint strncat(uint d, uint s, uint n)
    {
        uint e = d + (uint)M.StrLen(d), i = 0;
        for (; i < n; i++)
        {
            byte b = M.Read8(s + i);
            if (b == 0)
            {
                break;
            }

            M.Write8(e + i, b);
        }

        M.Write8(e + i, 0);
        return d;
    }

    [Export]
    public static int strncat_s(uint d, uint size, uint s, uint count)
    {
        strncat(d, s, count == 0xFFFFFFFF ? size : count);
        return 0;
    }

    [Export]
    public static int strncmp(uint a, uint b, uint n)
    {
        for (uint i = 0; i < n; i++)
        {
            int x = M.Read8(a + i), y = M.Read8(b + i);
            if (x != y)
            {
                return x < y ? -1 : 1;
            }

            if (x == 0)
            {
                return 0;
            }
        }

        return 0;
    }

    [Export]
    public static uint strncpy(uint d, uint s, uint n)
    {
        uint i = 0;
        for (; i < n; i++)
        {
            byte b = M.Read8(s + i);
            M.Write8(d + i, b);
            if (b == 0)
            {
                break;
            }
        }

        for (; i < n; i++)
        {
            M.Write8(d + i, 0);
        }

        return d;
    }

    [Export]
    public static int strncpy_s(uint d, uint size, uint s, uint count)
    {
        uint n = Math.Min(strnlen(s, count == 0xFFFFFFFF ? size - 1 : count), size - 1);
        M.Copy(d, s, n);
        M.Write8(d + n, 0);
        return 0;
    }

    [Export]
    public static uint strnlen(uint s, uint max)
    {
        uint n = 0;
        while (n < max && M.Read8(s + n) != 0)
        {
            n++;
        }

        return n;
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

    [Export]
    public static uint strxfrm(uint d, uint s, uint n)
    {
        uint len = strlen(s);
        if (n > len)
        {
            strcpy(d, s);
        }

        return len;
    }

    [Export("_strdup")]
    [Export("strdup")]
    public static uint _strdup(uint s)
    {
        if (s == 0)
        {
            return 0;
        }

        int n = M.StrLen(s);
        uint p = malloc((uint)n + 1);
        M.Copy(p, s, (uint)n + 1);
        return p;
    }

    [Export]
    public static uint _strerror(uint msg)
    {
        uint b = StaticBuf("strerror", 256);
        string m = msg != 0 ? A(msg) + ": " : string.Empty;
        E.WriteAnsiString(b, m + ErrStr(GetErrno()) + "\n");
        return b;
    }

    [Export("_stricmp")]
    [Export("_strcmpi")]
    [Export("stricmp")]
    [Export("strcmpi")]
    [Export("_stricmp_l")]
    public static int _stricmp(uint a, uint b)
    {
        for (uint i = 0; ; i++)
        {
            int x = ToLowerC(M.Read8(a + i)), y = ToLowerC(M.Read8(b + i));
            if (x != y)
            {
                return x - y;
            }

            if (x == 0)
            {
                return 0;
            }
        }
    }

    [Export]
    public static int _stricoll(uint a, uint b) => _stricmp(a, b);

    [Export]
    public static uint _strlwr(uint s)
    {
        for (uint p = s; ; p++)
        {
            byte b = M.Read8(p);
            if (b == 0)
            {
                return s;
            }

            M.Write8(p, (byte)ToLowerC(b));
        }
    }

    [Export]
    public static int _strlwr_s(uint s, uint n)
    {
        _strlwr(s);
        return 0;
    }

    [Export("_strnicmp")]
    [Export("strnicmp")]
    [Export("_strnicmp_l")]
    public static int _strnicmp(uint a, uint b, uint n)
    {
        for (uint i = 0; i < n; i++)
        {
            int x = ToLowerC(M.Read8(a + i)), y = ToLowerC(M.Read8(b + i));
            if (x != y)
            {
                return x - y;
            }

            if (x == 0)
            {
                return 0;
            }
        }

        return 0;
    }

    [Export]
    public static uint _strnset(uint s, int c, uint n)
    {
        M.Fill(s, (byte)c, Math.Min(n, (uint)M.StrLen(s)));
        return s;
    }

    [Export]
    public static uint _strrev(uint s)
    {
        var b = M.ReadBytes(s, M.StrLen(s));
        Array.Reverse(b);
        M.Write(s, b);
        return s;
    }

    [Export]
    public static uint _strset(uint s, int c)
    {
        M.Fill(s, (byte)c, (uint)M.StrLen(s));
        return s;
    }

    [Export]
    public static uint _strupr(uint s)
    {
        for (uint p = s; ; p++)
        {
            byte b = M.Read8(p);
            if (b == 0)
            {
                return s;
            }

            M.Write8(p, (byte)ToUpperC(b));
        }
    }

    [Export]
    public static int _strupr_s(uint s, uint n)
    {
        _strupr(s);
        return 0;
    }

    [Export]
    public static void _wperror(uint msg) => E.Console.WriteText(true, (msg != 0 ? U(msg) + ": " : string.Empty) + ErrStr(GetErrno()) + "\n");
}
