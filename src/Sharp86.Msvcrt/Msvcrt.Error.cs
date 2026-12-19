using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>msvcrt.dll: errno and error handlers.</summary>
public static partial class Msvcrt
{
    // Offsets inside the data block
    public const uint O_errno = 0x00;
    public const uint O_doserrno = 0x04;
    public const uint O_argc = 0x08;
    public const uint O_argv = 0x0C;
    public const uint O_wargv = 0x10;
    public const uint O_environ = 0x14;
    public const uint O_wenviron = 0x18;
    public const uint O_initenv = 0x1C;
    public const uint O_winitenv = 0x20;
    public const uint O_fmode = 0x24;
    public const uint O_commode = 0x28;
    public const uint O_acmdln = 0x2C;
    public const uint O_wcmdln = 0x30;
    public const uint O_pgmptr = 0x34;
    public const uint O_wpgmptr = 0x38;
    public const uint O_mbcurmax = 0x3C;
    public const uint O_pctype = 0x40;
    public const uint O_pwctype = 0x44;
    public const uint O_timezone = 0x48;
    public const uint O_daylight = 0x4C;
    public const uint O_dstbias = 0x50;
    public const uint O_tzname = 0x54;
    public const uint O_huge = 0x60;
    public const uint O_osver = 0x68;
    public const uint O_winver = 0x6C;
    public const uint O_winmajor = 0x70;
    public const uint O_winminor = 0x74;
    public const uint O_lccodepage = 0x78;
    public const uint O_apptype = 0x7C;
    public const uint O_tm = 0x100;
    public const uint O_asctime = 0x140;
    public const uint O_lconv = 0x180;
    public const uint O_ctype = 0x200;
    public const uint O_wctype = 0x410;
    public const uint O_strings = 0x620;
    public const uint O_curexc = 0x700;
    public const uint O_curctx = 0x704;
    public const uint O_pctype_ptr = 0x708;

    public static void SetErrno(int v) => M.Write32(D(O_errno), (uint)v);

    public static int GetErrno() => (int)M.Read32(D(O_errno));

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static void _crt_debugger_hook(int x)
    {
    }

    [Export]
    public static uint _errno() => D(O_errno);

    [Export]
    public static int _get_doserrno(uint p)
    {
        M.Write32(p, M.Read32(D(O_doserrno)));
        return 0;
    }

    [Export]
    public static int _get_errno(uint p)
    {
        M.Write32(p, M.Read32(D(O_errno)));
        return 0;
    }

    [Export]
    public static uint _get_invalid_parameter_handler() => 0;

    [Export]
    public static uint _get_purecall_handler() => 0;

    [Export]
    public static void _invalid_parameter(uint expr, uint func, uint file, uint line, uint res) => _invalid_parameter_noinfo(null!);

    [Export("_invalid_parameter_noinfo")]
    [Export("_invalid_parameter_noinfo_noreturn")]
    public static void _invalid_parameter_noinfo(ApiCall c)
    {
        E.Log($"sharp86: invalid parameter passed to a CRT function (caller 0x{c.ReturnAddress:X8}).");
        throw new ProcessExitException(unchecked((int)0xC0000417));
    }

    [Export]
    public static void _setusermatherr(uint fn)
    {
    }

    [Export]
    public static int _set_doserrno(uint v)
    {
        M.Write32(D(O_doserrno), v);
        return 0;
    }

    [Export]
    public static int _set_errno(int v)
    {
        SetErrno(v);
        return 0;
    }

    [Export]
    public static uint _set_error_mode(int m) => 0;

    [Export]
    public static uint _set_invalid_parameter_handler(uint fn) => 0;

    [Export("?_set_new_handler@@YAP6AHI@ZP6AHI@Z@Z")]
    public static uint _set_new_handler(uint fn) => 0;

    [Export]
    public static uint _set_purecall_handler(uint fn) => 0;

    [Export]
    public static uint _set_thread_local_invalid_parameter_handler(uint fn) => 0;

    [Export]
    public static void __crt_debugger_hook(int x)
    {
    }

    [Export]
    public static uint __doserrno() => D(O_doserrno);

    [Export]
    public static void __setusermatherr(uint fn)
    {
    }
}
