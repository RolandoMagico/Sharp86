using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>msvcrt.dll: environment variables.</summary>
public static partial class Msvcrt
{
    public static void RebuildEnviron()
    {
        var lines = E.Environment.Select(kv => kv.Key + "=" + kv.Value).ToList();
        uint a = StringArray(lines, false), w = StringArray(lines, true);
        M.Write32(_data + O_environ, a);
        M.Write32(_data + O_initenv, a);
        M.Write32(_data + O_wenviron, w);
        M.Write32(_data + O_winitenv, w);
    }

    // ------------------------------------------------------------------ Environment
    public static readonly Dictionary<string, uint> EnvCache = new();
    public static int PutEnv(string s)
    {
        int eq = s.IndexOf('=');
        if (eq <= 0)
        {
            return -1;
        }

        string k = s[..eq], v = s[(eq + 1)..];
        if (v.Length == 0)
        {
            E.Environment.Remove(k);
        }
        else
        {
            E.Environment[k] = v;
        }

        RebuildEnviron();
        return 0;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint getenv(uint name)
    {
        string n = A(name);
        if (!E.Environment.TryGetValue(n, out var v))
        {
            return 0;
        }

        string key = n.ToUpperInvariant() + "=" + v;
        if (!EnvCache.TryGetValue(key, out var p))
        {
            EnvCache[key] = p = Kernel32.AllocAnsiCp(v);
        }

        return p;
    }

    [Export]
    public static int getenv_s(uint pLen, uint buf, uint size, uint name)
    {
        if (!E.Environment.TryGetValue(A(name), out var v))
        {
            if (pLen != 0)
            {
                M.Write32(pLen, 0);
            }

            if (buf != 0 && size > 0)
            {
                M.Write8(buf, 0);
            }

            return 0;
        }

        if (pLen != 0)
        {
            M.Write32(pLen, (uint)v.Length + 1);
        }

        if (buf == 0 || size == 0)
        {
            return 0;
        }

        if (size < v.Length + 1)
        {
            return 34;
        }

        E.WriteAnsiString(buf, v);
        return 0;
    }

    [Export]
    public static int _dupenv_s(uint pBuf, uint pLen, uint name)
    {
        if (!E.Environment.TryGetValue(A(name), out var v))
        {
            M.Write32(pBuf, 0);
            if (pLen != 0)
            {
                M.Write32(pLen, 0);
            }

            return 0;
        }

        M.Write32(pBuf, Kernel32.AllocAnsiCp(v));
        if (pLen != 0)
        {
            M.Write32(pLen, (uint)v.Length + 1);
        }

        return 0;
    }

    [Export]
    [DataExport]
    public static uint _environ(ApiCall c) => D(O_environ);

    [Export]
    public static uint _get_initial_narrow_environment() => M.Read32(D(O_environ));

    [Export]
    public static uint _get_initial_wide_environment() => M.Read32(D(O_wenviron));

    [Export]
    public static int _initialize_narrow_environment()
    {
        EnsureInit();
        return 0;
    }

    [Export]
    public static int _initialize_wide_environment()
    {
        EnsureInit();
        return 0;
    }

    [Export]
    public static int _putenv(uint s) => PutEnv(A(s));

    [Export]
    public static int _putenv_s(uint n, uint v) => PutEnv(A(n) + "=" + A(v));

    [Export]
    [DataExport]
    public static uint _wenviron(ApiCall c) => D(O_wenviron);

    [Export]
    public static uint _wgetenv(uint name)
    {
        string n = U(name);
        if (!E.Environment.TryGetValue(n, out var v))
        {
            return 0;
        }

        string key = "W:" + n.ToUpperInvariant() + "=" + v;
        if (!EnvCache.TryGetValue(key, out var p))
        {
            EnvCache[key] = p = E.AllocUtf16(v);
        }

        return p;
    }

    [Export]
    public static int _wputenv(uint s) => PutEnv(U(s));

    [Export]
    public static int _wputenv_s(uint n, uint v) => PutEnv(U(n) + "=" + U(v));

    [Export]
    public static uint __p__environ() => D(O_environ);

    [Export]
    public static uint __p__wenviron() => D(O_wenviron);
}
