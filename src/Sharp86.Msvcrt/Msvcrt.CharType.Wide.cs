using Sharp86.Runtime;

namespace Sharp86.Dlls;

/// <summary>msvcrt.dll: wide character classification.</summary>
public static partial class Msvcrt
{
    [Export]
    public static uint btowc(int c) => c < 0 ? 0xFFFFu : Emulator.Ansi.GetString([(byte)c])[0];

    [Export]
    public static int iswalnum(uint c) => char.IsLetterOrDigit((char)c) ? 0x107 : 0;

    [Export]
    public static int iswalpha(uint c) => char.IsLetter((char)c) ? 0x103 : 0;

    [Export]
    public static int iswascii(uint c) => c < 128 ? 1 : 0;

    [Export]
    public static int iswcntrl(uint c) => char.IsControl((char)c) ? 0x20 : 0;

    [Export]
    public static int iswctype(uint c, uint mask) => Kernel32.CType1((char)c) & (int)mask;

    [Export]
    public static int iswdigit(uint c) => c >= '0' && c <= '9' ? 4 : 0;

    [Export]
    public static int iswgraph(uint c) => !char.IsControl((char)c) && c != ' ' ? 1 : 0;

    [Export]
    public static int iswlower(uint c) => char.IsLower((char)c) ? 2 : 0;

    [Export]
    public static int iswprint(uint c) => !char.IsControl((char)c) ? 1 : 0;

    [Export]
    public static int iswpunct(uint c) => char.IsPunctuation((char)c) || char.IsSymbol((char)c) ? 0x10 : 0;

    [Export]
    public static int iswspace(uint c) => char.IsWhiteSpace((char)c) ? 8 : 0;

    [Export]
    public static int iswupper(uint c) => char.IsUpper((char)c) ? 1 : 0;

    [Export]
    public static int iswxdigit(uint c) => char.IsAsciiHexDigit((char)c) ? 0x80 : 0;

    [Export]
    public static int is_wctype(uint c, uint mask) => iswctype(c, mask);

    [Export]
    public static uint towlower(uint c) => char.ToLowerInvariant((char)c);

    [Export]
    public static uint towupper(uint c) => char.ToUpperInvariant((char)c);

    [Export]
    public static int wctob(uint c)
    {
        var b = Emulator.Ansi.GetBytes([(char)c]);
        return b[0] == '?' && c != '?' ? -1 : b[0];
    }
}
