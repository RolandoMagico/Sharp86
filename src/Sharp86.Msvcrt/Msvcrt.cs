using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>msvcrt.dll (+ ucrtbase, api-ms-win-crt-*, vcruntime140, msvcr*): program start-up: arguments, initializers and the variables of the C runtime.</summary>
[Dll("msvcrt.dll", Cdecl = true)]
public static partial class Msvcrt
{
    public static uint _data; // block holding the global CRT variables
    public static bool _inited;
    public static readonly List<string> _argv = [];

    public static void EnsureInit()
    {
        if (_inited)
        {
            return;
        }

        _inited = true;
        _data = E.ProcessHeap.Alloc(0x1000, true);
        InitStdio();
        // argv / environ
        _argv.Add(E.ExeWinPath);
        _argv.AddRange(E.Options.Args);
        M.Write32(_data + O_argc, (uint)_argv.Count);
        M.Write32(_data + O_argv, StringArray(_argv, false));
        M.Write32(_data + O_wargv, StringArray(_argv, true));
        RebuildEnviron();
        M.Write32(_data + O_acmdln, Kernel32.GetCommandLineA());
        M.Write32(_data + O_wcmdln, Kernel32.GetCommandLineW());
        M.Write32(_data + O_pgmptr, Kernel32.AllocAnsiCp(E.ExeWinPath));
        M.Write32(_data + O_wpgmptr, E.AllocUtf16(E.ExeWinPath));
        M.Write32(_data + O_mbcurmax, 1);
        M.Write32(_data + O_lccodepage, 1252);
        M.Write64(_data + O_huge, BitConverter.DoubleToUInt64Bits(double.PositiveInfinity));
        M.Write32(_data + O_osver, 19045);
        M.Write32(_data + O_winver, 0x0A00);
        M.Write32(_data + O_winmajor, 10);
        M.Write32(_data + O_winminor, 0);
        // ctype tables ("C" locale); _ctype[0] is EOF, _pctype points to _ctype+1
        uint ct = _data + O_ctype;
        for (int c = 0; c < 256; c++)
        {
            M.Write16(ct + 2 + (uint)c * 2, CType(c));
        }

        M.Write32(_data + O_pctype, ct + 2);
        M.Write32(_data + O_pctype_ptr, ct + 2);
        uint wct = _data + O_wctype;
        for (int c = 0; c < 256; c++)
        {
            M.Write16(wct + (uint)c * 2, CType(c));
        }

        M.Write32(_data + O_pwctype, wct);
        // Time zone
        var tz = TimeZoneInfo.Local;
        M.Write32(_data + O_timezone, (uint)(int)-tz.BaseUtcOffset.TotalSeconds);
        M.Write32(_data + O_daylight, tz.SupportsDaylightSavingTime ? 1u : 0u);
        M.Write32(_data + O_dstbias, unchecked((uint)-3600));
        uint s = _data + O_strings;
        E.WriteAnsiString(s, Abbrev(tz.StandardName));
        E.WriteAnsiString(s + 0x20, Abbrev(tz.DaylightName));
        M.Write32(_data + O_tzname, s);
        M.Write32(_data + O_tzname + 4, s + 0x20);
        // lconv: decimal_point ".", everything else empty
        uint dot = s + 0x40, empty = s + 0x44, chmax = s + 0x48;
        E.WriteAnsiString(dot, ".");
        M.Write8(empty, 0);
        M.Write8(chmax, 127);
        for (uint i = 0; i < 10; i++)
        {
            M.Write32(_data + O_lconv + i * 4, empty);
        }

        M.Write32(_data + O_lconv, dot);
        for (uint i = 0; i < 8; i++)
        {
            M.Write8(_data + O_lconv + 40 + i, 127);
        }
    }

    public static string Abbrev(string name) => name.Length <= 15 ? name : string.Concat(name.Split(' ').Where(w => w.Length > 0).Select(w => w[0]));

    public static uint StringArray(IList<string> items, bool wide)
    {
        uint arr = E.ProcessHeap.Alloc((uint)(items.Count + 1) * 4, true);
        for (int i = 0; i < items.Count; i++)
        {
            M.Write32(arr + (uint)i * 4, wide ? E.AllocUtf16(items[i]) : Kernel32.AllocAnsiCp(items[i]));
        }

        return arr;
    }

    public static uint D(uint off)
    {
        EnsureInit();
        return _data + off;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    [DataExport]
    public static uint _acmdln(ApiCall c) => D(O_acmdln);

    [Export]
    [DataExport]
    public static uint _commode(ApiCall c) => D(O_commode);

    [Export]
    public static int _configure_narrow_argv(int mode)
    {
        EnsureInit();
        return 0;
    }

    [Export]
    public static int _configure_wide_argv(int mode)
    {
        EnsureInit();
        return 0;
    }

    [Export]
    [DataExport]
    public static uint _fmode(ApiCall c) => D(O_fmode);

    [Export]
    public static int _get_fmode(uint p)
    {
        M.Write32(p, M.Read32(D(O_fmode)));
        return 0;
    }

    [Export]
    public static uint _get_narrow_winmain_command_line()
    {
        // command line without the program name
        string args = string.Join(' ', E.Options.Args.Select(a => a.Contains(' ') ? "\"" + a + "\"" : a));
        return Kernel32.AllocAnsiCp(args);
    }

    [Export]
    public static uint _get_output_format() => 0;

    [Export]
    public static int _get_pgmptr(uint p)
    {
        M.Write32(p, M.Read32(D(O_pgmptr)));
        return 0;
    }

    [Export]
    public static uint _get_wide_winmain_command_line() => E.AllocUtf16(string.Join(' ', E.Options.Args.Select(a => a.Contains(' ') ? "\"" + a + "\"" : a)));

    [Export]
    public static int _get_wpgmptr(uint p)
    {
        M.Write32(p, M.Read32(D(O_wpgmptr)));
        return 0;
    }

    [Export]
    public static void _initterm(uint begin, uint end)
    {
        for (uint p = begin; p < end; p += 4)
        {
            uint fn = M.Read32(p);
            if (fn != 0 && fn != 0xFFFFFFFF)
            {
                E.CallGuest(fn);
            }
        }
    }

    [Export]
    public static int _initterm_e(uint begin, uint end)
    {
        for (uint p = begin; p < end; p += 4)
        {
            uint fn = M.Read32(p);
            if (fn != 0 && fn != 0xFFFFFFFF)
            {
                uint r = E.CallGuest(fn);
                if (r != 0)
                {
                    return (int)r;
                }
            }
        }

        return 0;
    }

    [Export]
    [DataExport]
    public static uint _osver(ApiCall c) => D(O_osver);

    [Export]
    [DataExport]
    public static uint _pgmptr(ApiCall c) => D(O_pgmptr);

    [Export]
    public static int _query_app_type() => (int)M.Read32(D(O_apptype));

    [Export]
    public static void _set_app_type(int t) => M.Write32(D(O_apptype), (uint)t);

    [Export]
    public static int _set_fmode(int m)
    {
        M.Write32(D(O_fmode), (uint)m);
        return 0;
    }

    [Export]
    public static uint _set_output_format(uint f) => 0;

    [Export]
    [DataExport]
    public static uint _wcmdln(ApiCall c) => D(O_wcmdln);

    [Export]
    [DataExport]
    public static uint _winmajor(ApiCall c) => D(O_winmajor);

    [Export]
    [DataExport]
    public static uint _winminor(ApiCall c) => D(O_winminor);

    [Export]
    [DataExport]
    public static uint _winver(ApiCall c) => D(O_winver);

    [Export]
    [DataExport]
    public static uint _wpgmptr(ApiCall c) => D(O_wpgmptr);

    [Export]
    [DataExport]
    public static uint __argc(ApiCall c) => D(O_argc);

    [Export]
    [DataExport]
    public static uint __argv(ApiCall c) => D(O_argv);

    [Export]
    public static int __crtGetShowWindowMode() => 10;

    [Export]
    public static int __getmainargs(uint pArgc, uint pArgv, uint pEnv, int wildcard, uint startInfo)
    {
        EnsureInit();
        M.Write32(pArgc, M.Read32(_data + O_argc));
        M.Write32(pArgv, M.Read32(_data + O_argv));
        M.Write32(pEnv, M.Read32(_data + O_environ));
        return 0;
    }

    [Export]
    [DataExport]
    public static uint __initenv(ApiCall c) => D(O_initenv);

    [Export]
    public static uint __p__acmdln() => D(O_acmdln);

    [Export]
    public static uint __p__commode() => D(O_commode);

    [Export]
    public static uint __p__fmode() => D(O_fmode);

    [Export]
    public static uint __p__pgmptr() => D(O_pgmptr);

    [Export]
    public static uint __p__wcmdln() => D(O_wcmdln);

    [Export]
    public static uint __p__wpgmptr() => D(O_wpgmptr);

    [Export]
    public static uint __p___argc() => D(O_argc);

    [Export]
    public static uint __p___argv() => D(O_argv);

    [Export]
    public static uint __p___initenv() => D(O_initenv);

    [Export]
    public static uint __p___wargv() => D(O_wargv);

    [Export]
    public static uint __p___winitenv() => D(O_winitenv);

    [Export]
    public static void __set_app_type(int t) => M.Write32(D(O_apptype), (uint)t);

    [Export]
    [DataExport]
    public static uint __wargv(ApiCall c) => D(O_wargv);

    [Export]
    public static int __wgetmainargs(uint pArgc, uint pArgv, uint pEnv, int wildcard, uint startInfo)
    {
        EnsureInit();
        M.Write32(pArgc, M.Read32(_data + O_argc));
        M.Write32(pArgv, M.Read32(_data + O_wargv));
        M.Write32(pEnv, M.Read32(_data + O_wenviron));
        return 0;
    }

    [Export]
    [DataExport]
    public static uint __winitenv(ApiCall c) => D(O_winitenv);
}
