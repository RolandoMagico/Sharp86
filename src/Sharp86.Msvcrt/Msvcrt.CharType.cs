using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: character classification.</content>
public static partial class Msvcrt
{
    public static int ToLowerC(int c) => c >= 'A' && c <= 'Z' ? c + 32 : c;

    public static int ToUpperC(int c) => c >= 'a' && c <= 'z' ? c - 32 : c;

    // ------------------------------------------------------------------ ctype (char)
    public static int CT(int c) => c is >= -1 and <= 255 ? (c < 0 ? 0 : CType(c)) : 0;

    public static ushort CType(int c)
    {
        ushort f = 0;
        if (c >= 'A' && c <= 'Z')
        {
            f |= 0x1 | 0x100;
        }

        if (c >= 'a' && c <= 'z')
        {
            f |= 0x2 | 0x100;
        }

        if (c >= '0' && c <= '9')
        {
            f |= 0x4;
        }

        if (c is ' ' or (>= 9 and <= 13))
        {
            f |= 0x8;
        }

        if (c is ' ' or '\t')
        {
            f |= 0x40;
        }

        if (c is > 32 and < 127 && !char.IsAsciiLetterOrDigit((char)c))
        {
            f |= 0x10;
        }

        if (c < 32 || c == 127)
        {
            f |= 0x20;
        }

        if (char.IsAsciiHexDigit((char)c) && c < 128)
        {
            f |= 0x80;
        }

        return f;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static int isalnum(int c) => CT(c) & 0x107;

    [Export]
    public static int isalpha(int c) => CT(c) & 0x103;

    [Export]
    public static int isblank(int c) => c is ' ' or '\t' ? 0x40 : 0;

    [Export]
    public static int iscntrl(int c) => CT(c) & 0x20;

    [Export]
    public static int isdigit(int c) => CT(c) & 0x4;

    [Export]
    public static int isgraph(int c) => c > 32 && c < 127 ? 1 : 0;

    [Export]
    public static int islower(int c) => CT(c) & 0x2;

    [Export]
    public static int isprint(int c) => c >= 32 && c < 127 ? 1 : 0;

    [Export]
    public static int ispunct(int c) => CT(c) & 0x10;

    [Export]
    public static int isspace(int c) => CT(c) & 0x8;

    [Export]
    public static int isupper(int c) => CT(c) & 0x1;

    [Export]
    public static int isxdigit(int c) => CT(c) & 0x80;

    [Export]
    public static int tolower(int c) => ToLowerC(c);

    [Export]
    public static int toupper(int c) => ToUpperC(c);

    [Export]
    [DataExport]
    public static uint _ctype(ApiCall c) => D(O_ctype);

    [Export]
    public static int _isctype(int c, int mask) => CT(c) & mask;

    [Export]
    public static int _isctype_l(int c, int mask, uint loc) => CT(c) & mask;

    [Export]
    public static int _ismbblead(uint c) => 0;

    [Export]
    public static int _ismbbtrail(uint c) => 0;

    [Export]
    public static int _ismbcdigit(uint c) => isdigit((int)c);

    [Export]
    public static int _ismbcspace(uint c) => isspace((int)c);

    [Export]
    [DataExport]
    public static uint _pctype(ApiCall c) => D(O_pctype);

    [Export]
    [DataExport]
    public static uint _pwctype(ApiCall c) => D(O_pwctype);

    [Export]
    public static int _tolower(int c) => c + 32;

    [Export("_tolower_l")]
    public static int _tolower_l(int c, uint l) => ToLowerC(c);

    [Export]
    public static int _toupper(int c) => c - 32;

    [Export("_toupper_l")]
    public static int _toupper_l(int c, uint l) => ToUpperC(c);

    [Export("__isascii")]
    [Export("isascii")]
    public static int __isascii(int c) => (uint)c < 128 ? 1 : 0;

    [Export("__iscsym")]
    public static int __iscsym(int c) => isalnum(c) != 0 || c == '_' ? 1 : 0;

    [Export("__iscsymf")]
    public static int __iscsymf(int c) => isalpha(c) != 0 || c == '_' ? 1 : 0;

    [Export]
    public static uint __pctype_func() => M.Read32(D(O_pctype));

    [Export]
    public static uint __pwctype_func() => M.Read32(D(O_pwctype));

    [Export]
    public static uint __p__pctype() => D(O_pctype);

    [Export]
    public static uint __p__pwctype() => D(O_pwctype);

    [Export("__toascii")]
    [Export("toascii")]
    public static int __toascii(int c) => c & 0x7F;
}
