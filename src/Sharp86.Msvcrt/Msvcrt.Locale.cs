using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: locales and code pages.</content>
public static partial class Msvcrt
{
    [Export]
    public static uint localeconv() => D(O_lconv);

    [Export]
    public static uint setlocale(int cat, uint locale)
    {
        uint b = StaticBuf("locale", 32);
        E.WriteAnsiString(b, "C");
        if (locale == 0)
        {
            return b;
        }

        string l = A(locale);
        return l is "" or "C" or "POSIX" || l.StartsWith("English", StringComparison.OrdinalIgnoreCase) || l.StartsWith("en", StringComparison.OrdinalIgnoreCase) || l == ".1252" || l == ".ACP" || l == ".OCP" ? b : 0;
    }

    [Export]
    public static int _configthreadlocale(int x) => 0;

    [Export]
    public static uint _create_locale(int cat, uint name) => D(O_strings + 0x80);

    [Export]
    public static void _free_locale(uint l)
    {
    }

    [Export]
    public static int _getmbcp() => 0;

    [Export]
    public static uint _get_current_locale() => D(O_strings + 0x80);

    [Export]
    public static int _setmbcp(int cp) => 0;

    [Export]
    public static uint _wcreate_locale(int cat, uint name) => D(O_strings + 0x80);

    [Export]
    public static uint _wsetlocale(int cat, uint locale)
    {
        uint b = StaticBuf("wlocale", 64);
        M.WriteUtf16(b, "C");
        return b;
    }

    [Export]
    public static uint __lconv_init() => 0;

    [Export]
    [DataExport]
    public static uint __lc_codepage(ApiCall c) => D(O_lccodepage);

    [Export]
    [DataExport]
    public static uint __mb_cur_max(ApiCall c) => D(O_mbcurmax);

    [Export]
    public static int __mb_cur_max_func() => 1;

    [Export]
    public static uint __p___mb_cur_max() => D(O_mbcurmax);

    [Export]
    public static uint ___lc_codepage_func() => 1252;

    [Export]
    public static uint ___lc_collate_cp_func() => 1252;

    [Export]
    public static uint ___lc_handle_func() => D(O_strings + 0x80);

    [Export]
    public static int ___mb_cur_max_func() => 1;

    [Export]
    public static int ___mb_cur_max_l_func(uint loc) => 1;
}
