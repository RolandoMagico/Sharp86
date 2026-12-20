using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: converting numbers to strings.</content>
public static partial class Msvcrt
{
    public static string ToRadix(ulong v, int radix)
    {
        if (v == 0)
        {
            return "0";
        }

        var sb = new StringBuilder();
        while (v > 0)
        {
            int d = (int)(v % (ulong)radix);
            sb.Insert(0, (char)(d < 10 ? '0' + d : 'a' + d - 10));
            v /= (ulong)radix;
        }

        return sb.ToString();
    }

    public static uint ItoaOut(string s, uint buf)
    {
        E.WriteAnsiString(buf, s);
        return buf;
    }

    public static uint CvtCore(double v, int digits, uint pDec, uint pSign, bool fixedMode)
    {
        M.Write32(pSign, v < 0 ? 1u : 0u);
        v = Math.Abs(v);
        string s;
        int dec;
        if (v == 0)
        {
            s = new string('0', Math.Max(digits, 1));
            dec = fixedMode ? 1 : 0;
        }
        else
        {
            int exp = (int)Math.Floor(Math.Log10(v)) + 1;
            int nd = fixedMode ? Math.Max(exp + digits, 0) : Math.Max(digits, 1);
            string e = v.ToString("E" + Math.Max(nd - 1, 0), System.Globalization.CultureInfo.InvariantCulture);
            int ePos = e.IndexOf('E');
            s = e[..ePos].Replace(".", string.Empty);
            dec = int.Parse(e[(ePos + 1)..]) + 1;
            if (nd == 0)
            {
                s = string.Empty;
            }
        }

        M.Write32(pDec, (uint)dec);
        uint buf = StaticBuf("cvt", 400);
        E.WriteAnsiString(buf, s.Length > 349 ? s[..349] : s);
        return buf;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint _ecvt(double v, int digits, uint pDec, uint pSign) => CvtCore(v, digits, pDec, pSign, false);

    [Export]
    public static uint _fcvt(double v, int digits, uint pDec, uint pSign) => CvtCore(v, digits, pDec, pSign, true);

    [Export]
    public static uint _gcvt(double v, int digits, uint buf)
    {
        E.WriteAnsiString(buf, CFormat.FormatDouble(Math.Abs(v), 'g', digits, false).Insert(0, v < 0 ? "-" : string.Empty));
        return buf;
    }

    [Export]
    public static uint _i64toa(long v, uint buf, int radix) => ItoaOut(radix == 10 && v < 0 ? "-" + ToRadix((ulong)-v, 10) : ToRadix((ulong)v, radix), buf);

    [Export]
    public static int _i64toa_s(long v, uint buf, uint size, int radix)
    {
        _i64toa(v, buf, radix);
        return 0;
    }

    [Export]
    public static uint _itoa(int v, uint buf, int radix) => ItoaOut(radix == 10 && v < 0 ? "-" + ToRadix((ulong)-(long)v, 10) : ToRadix((uint)v, radix), buf);

    [Export]
    public static int _itoa_s(int v, uint buf, uint size, int radix)
    {
        _itoa(v, buf, radix);
        return 0;
    }

    [Export]
    public static uint _itow(int v, uint buf, int radix)
    {
        M.WriteUtf16(buf, radix == 10 && v < 0 ? "-" + ToRadix((ulong)-(long)v, 10) : ToRadix((uint)v, radix));
        return buf;
    }

    [Export]
    public static int _itow_s(int v, uint buf, uint size, int radix)
    {
        _itow(v, buf, radix);
        return 0;
    }

    [Export]
    public static uint _ltoa(int v, uint buf, int radix) => _itoa(v, buf, radix);

    [Export]
    public static int _ltoa_s(int v, uint buf, uint size, int radix)
    {
        _itoa(v, buf, radix);
        return 0;
    }

    [Export]
    public static uint _ltow(int v, uint buf, int radix) => _itow(v, buf, radix);

    [Export]
    public static uint _ui64toa(ulong v, uint buf, int radix) => ItoaOut(ToRadix(v, radix), buf);

    [Export]
    public static int _ui64toa_s(ulong v, uint buf, uint size, int radix)
    {
        _ui64toa(v, buf, radix);
        return 0;
    }

    [Export]
    public static uint _ultoa(uint v, uint buf, int radix) => ItoaOut(ToRadix(v, radix), buf);

    [Export]
    public static int _ultoa_s(uint v, uint buf, uint size, int radix)
    {
        _ultoa(v, buf, radix);
        return 0;
    }

    [Export]
    public static uint _ultow(uint v, uint buf, int radix)
    {
        M.WriteUtf16(buf, ToRadix(v, radix));
        return buf;
    }
}
