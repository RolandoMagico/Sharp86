using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: converting strings to numbers.</content>
public static partial class Msvcrt
{
    public static long ParseInteger(string s, int radix, out int consumed, bool unsignedResult, out bool overflow)
    {
        int i = 0;
        overflow = false;
        while (i < s.Length && char.IsWhiteSpace(s[i]))
        {
            i++;
        }

        bool neg = false;
        if (i < s.Length && (s[i] == '+' || s[i] == '-'))
        {
            neg = s[i] == '-';
            i++;
        }

        if ((radix == 0 || radix == 16) && i + 1 < s.Length && s[i] == '0' && (s[i + 1] == 'x' || s[i + 1] == 'X') && i + 2 < s.Length && char.IsAsciiHexDigit(s[i + 2]))
        {
            radix = 16;
            i += 2;
        }
        else if (radix == 0)
        {
            radix = i < s.Length && s[i] == '0' ? 8 : 10;
        }

        int start = i;
        ulong v = 0;
        while (i < s.Length)
        {
            int d = char.IsAsciiDigit(s[i]) ? s[i] - '0' : char.IsAsciiLetter(s[i]) ? char.ToLowerInvariant(s[i]) - 'a' + 10 : 99;
            if (d >= radix)
            {
                break;
            }

            ulong nv = unchecked((v * (ulong)radix) + (ulong)d);
            if (nv / (ulong)radix != v && !overflow)
            {
                overflow = true;
            }

            v = nv;
            i++;
        }

        consumed = i == start ? 0 : i;
        return neg ? unchecked(-(long)v) : (long)v;
    }

    public static string AnsiAt(uint p, int max = 512) => M.ReadAnsi(p, max);

    public static void EndPtr(uint pEnd, uint s, int consumed, int charSize)
    {
        if (pEnd != 0)
        {
            M.Write32(pEnd, s + (uint)(consumed * charSize));
        }
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static double atof(uint s) => CFormat.ParseDoublePrefix(AnsiAt(s)).Value;

    [Export]
    public static int atoi(uint s) => (int)ParseInteger(AnsiAt(s), 10, out _, false, out _);

    [Export]
    public static int atol(uint s) => atoi(s);

    [Export]
    public static double strtod(uint s, uint pEnd)
    {
        var (v, n) = CFormat.ParseDoublePrefix(AnsiAt(s));
        EndPtr(pEnd, s, n, 1);
        return v;
    }

    [Export]
    public static float strtof(uint s, uint pEnd) => (float)strtod(s, pEnd);

    [Export]
    public static int strtol(uint s, uint pEnd, int radix)
    {
        long v = ParseInteger(AnsiAt(s), radix, out int n, false, out bool ovf);
        EndPtr(pEnd, s, n, 1);
        if (ovf || v > int.MaxValue || v < int.MinValue)
        {
            SetErrno(34);
            return v < 0 ? int.MinValue : int.MaxValue;
        }

        return (int)v;
    }

    [Export]
    public static double strtold(uint s, uint pEnd) => strtod(s, pEnd);

    [Export]
    public static uint strtoul(uint s, uint pEnd, int radix)
    {
        long v = ParseInteger(AnsiAt(s), radix, out int n, true, out bool ovf);
        EndPtr(pEnd, s, n, 1);
        if (ovf || (v > uint.MaxValue && v > 0))
        {
            SetErrno(34);
            return uint.MaxValue;
        }

        return (uint)v;
    }

    [Export]
    public static double wcstod(uint s, uint pEnd)
    {
        var (v, n) = CFormat.ParseDoublePrefix(U(s));
        EndPtr(pEnd, s, n, 2);
        return v;
    }

    [Export]
    public static float wcstof(uint s, uint pEnd) => (float)wcstod(s, pEnd);

    [Export]
    public static int wcstol(uint s, uint pEnd, int radix)
    {
        long v = ParseInteger(U(s), radix, out int n, false, out _);
        EndPtr(pEnd, s, n, 2);
        return (int)Math.Clamp(v, int.MinValue, int.MaxValue);
    }

    [Export]
    public static uint wcstoul(uint s, uint pEnd, int radix)
    {
        long v = ParseInteger(U(s), radix, out int n, true, out _);
        EndPtr(pEnd, s, n, 2);
        return (uint)v;
    }

    [Export]
    public static int _atodbl(uint pd, uint s)
    {
        M.Write64(pd, BitConverter.DoubleToUInt64Bits(atof(s)));
        return 0;
    }

    [Export]
    public static int _atoflt(uint pf, uint s)
    {
        M.Write32(pf, BitConverter.SingleToUInt32Bits((float)atof(s)));
        return 0;
    }

    [Export]
    public static double _atof_l(uint s, uint l) => atof(s);

    [Export("_atoi64")]
    [Export("atoll")]
    public static long _atoi64(uint s) => ParseInteger(AnsiAt(s), 10, out _, false, out _);

    [Export]
    public static double _strtod_l(uint s, uint pEnd, uint loc) => strtod(s, pEnd);

    [Export("_strtoi64")]
    [Export("strtoll")]
    [Export("strtoimax")]
    public static long _strtoi64(uint s, uint pEnd, int radix)
    {
        long v = ParseInteger(AnsiAt(s), radix, out int n, false, out _);
        EndPtr(pEnd, s, n, 1);
        return v;
    }

    [Export("_strtoui64")]
    [Export("strtoull")]
    [Export("strtoumax")]
    public static ulong _strtoui64(uint s, uint pEnd, int radix)
    {
        long v = ParseInteger(AnsiAt(s), radix, out int n, true, out _);
        EndPtr(pEnd, s, n, 1);
        return (ulong)v;
    }

    [Export("_wcstoi64")]
    [Export("wcstoll")]
    public static long _wcstoi64(uint s, uint pEnd, int radix)
    {
        long v = ParseInteger(U(s), radix, out int n, false, out _);
        EndPtr(pEnd, s, n, 2);
        return v;
    }

    [Export("_wcstoui64")]
    [Export("wcstoull")]
    public static ulong _wcstoui64(uint s, uint pEnd, int radix)
    {
        long v = ParseInteger(U(s), radix, out int n, true, out _);
        EndPtr(pEnd, s, n, 2);
        return (ulong)v;
    }

    [Export]
    public static double _wtof(uint s) => CFormat.ParseDoublePrefix(U(s)).Value;

    [Export]
    public static int _wtoi(uint s) => (int)ParseInteger(U(s), 10, out _, false, out _);

    [Export("_wtoi64")]
    [Export("_wtoll")]
    public static long _wtoi64(uint s) => ParseInteger(U(s), 10, out _, false, out _);

    [Export]
    public static int _wtol(uint s) => _wtoi(s);
}
