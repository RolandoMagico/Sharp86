using System.Globalization;
using System.Text;
using Sharp86.Core;
using Sharp86.Runtime;

namespace Sharp86.Api;

/// <summary>printf/scanf formatting of the C runtime, entirely in .NET.</summary>
public static class CFormat
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>
    /// Formats like printf. wideOut=true: the result is UTF-16 text (wprintf); otherwise each char is one ANSI byte.
    /// In wprintf, %s means a wchar_t* string (Microsoft semantics) and %S a char* string.
    /// </summary>
    /// <param name="mem">Guest memory.</param>
    /// <param name="fmt">Format string.</param>
    /// <param name="va">Arguments of the format string.</param>
    /// <param name="wideOut">The result is UTF-16 text instead of ANSI bytes.</param>
    /// <returns>The formatted text.</returns>
    public static string Printf(Memory mem, string fmt, VaList va, bool wideOut)
    {
        var sb = new StringBuilder();
        int i = 0;
        while (i < fmt.Length)
        {
            char ch = fmt[i++];
            if (ch != '%')
            {
                sb.Append(ch);
                continue;
            }

            if (i >= fmt.Length)
            {
                break;
            }

            if (fmt[i] == '%')
            {
                sb.Append('%');
                i++;
                continue;
            }

            bool left = false, plus = false, space = false, alt = false, zero = false;
            for (; i < fmt.Length; i++)
            {
                char f = fmt[i];
                if (f == '-')
                {
                    left = true;
                }
                else if (f == '+')
                {
                    plus = true;
                }
                else if (f == ' ')
                {
                    space = true;
                }
                else if (f == '#')
                {
                    alt = true;
                }
                else if (f == '0')
                {
                    zero = true;
                }
                else
                {
                    break;
                }
            }

            int width = -1;
            if (i < fmt.Length && fmt[i] == '*')
            {
                width = (int)va.U32();
                if (width < 0)
                {
                    left = true;
                    width = -width;
                }

                i++;
            }
            else
            {
                while (i < fmt.Length && char.IsAsciiDigit(fmt[i]))
                {
                    width = (Math.Max(width, 0) * 10) + (fmt[i] - '0');
                    i++;
                }
            }

            int prec = -1;
            if (i < fmt.Length && fmt[i] == '.')
            {
                i++;
                prec = 0;
                if (i < fmt.Length && fmt[i] == '*')
                {
                    prec = (int)va.U32();
                    if (prec < 0)
                    {
                        prec = -1;
                    }

                    i++;
                }
                else
                {
                    while (i < fmt.Length && char.IsAsciiDigit(fmt[i]))
                    {
                        prec = (prec * 10) + (fmt[i] - '0');
                        i++;
                    }
                }
            }

            // length modifier: 1=h 2=hh 3=l 4=ll/I64 5=L 6=w
            int len = 0;
            while (i < fmt.Length)
            {
                char l = fmt[i];
                if (l == 'h')
                {
                    len = len == 1 ? 2 : 1;
                    i++;
                }
                else if (l == 'l')
                {
                    len = len == 3 ? 4 : 3;
                    i++;
                }
                else if (l == 'L' || l == 'q')
                {
                    len = 5;
                    i++;
                }
                else if (l == 'w')
                {
                    len = 6;
                    i++;
                }
                else if (l == 'I')
                {
                    if (i + 2 < fmt.Length && fmt[i + 1] == '6' && fmt[i + 2] == '4')
                    {
                        len = 4;
                        i += 3;
                    }
                    else if (i + 2 < fmt.Length && fmt[i + 1] == '3' && fmt[i + 2] == '2')
                    {
                        len = 0;
                        i += 3;
                    }
                    else
                    {
                        len = 0;
                        i++;
                    }
                }
                else if (l == 'z' || l == 't')
                {
                    len = 0;
                    i++;
                }
                else if (l == 'j')
                {
                    len = 4;
                    i++;
                }
                else
                {
                    break;
                }
            }

            if (i >= fmt.Length)
            {
                break;
            }

            char conv = fmt[i++];

            string prefix = string.Empty, body;
            bool numeric = true;
            switch (conv)
            {
                case 'd':
                case 'i':
                    {
                        long v = len == 4 ? (long)va.U64() : len == 1 ? (short)va.U32() : len == 2 ? (sbyte)va.U32() : (int)va.U32();
                        ulong mag = v < 0 ? (ulong)(-(v + 1)) + 1 : (ulong)v;
                        body = IntDigits(mag, 10, false, prec);
                        prefix = v < 0 ? "-" : plus ? "+" : space ? " " : string.Empty;
                        break;
                    }

                case 'u':
                case 'o':
                case 'x':
                case 'X':
                case 'b':
                    {
                        ulong v = len == 4 ? va.U64() : len == 1 ? (ushort)va.U32() : len == 2 ? (byte)va.U32() : va.U32();
                        int radix = conv == 'u' ? 10 : conv == 'o' ? 8 : conv == 'b' ? 2 : 16;
                        body = IntDigits(v, radix, conv == 'X', prec);
                        if (alt && v != 0 && radix == 16)
                        {
                            prefix = conv == 'X' ? "0X" : "0x";
                        }

                        if (alt && radix == 8 && !body.StartsWith('0'))
                        {
                            body = "0" + body;
                        }

                        break;
                    }

                case 'p':
                    body = va.U32().ToString("X8");
                    numeric = false;
                    break;
                case 'c':
                case 'C':
                    {
                        uint v = va.U32();
                        bool wideChar = len == 3 || len == 6 || (len != 1 && (conv == 'C' ? !wideOut : wideOut));
                        body = wideChar ? WideToOut(((char)(ushort)v).ToString(), wideOut) : NarrowToOut(new[] { (byte)v }, wideOut);
                        numeric = false;
                        break;
                    }

                case 's':
                case 'S':
                case 'Z':
                    {
                        uint p = va.U32();
                        bool wideStr = len == 3 || len == 6 || (len != 1 && (conv == 'S' ? !wideOut : wideOut));
                        if (conv == 'Z')
                        {
                            // ANSI_STRING / UNICODE_STRING
                            if (p == 0)
                            {
                                body = "(null)";
                            }
                            else
                            {
                                int blen = mem.Read16(p);
                                uint buf = mem.Read32(p + 4);
                                body = wideStr ? WideToOut(mem.ReadUtf16(buf, blen / 2), wideOut) : NarrowToOut(mem.ReadBytes(buf, blen), wideOut);
                            }
                        }
                        else if (p == 0)
                        {
                            body = "(null)";
                        }
                        else if (wideStr)
                        {
                            int max = prec >= 0 ? prec : int.MaxValue;
                            body = WideToOut(mem.ReadUtf16(p, max), wideOut);
                        }
                        else
                        {
                            int n = 0;
                            int max = prec >= 0 ? prec : int.MaxValue;
                            while (n < max && mem.Read8(p + (uint)n) != 0)
                            {
                                n++;
                            }

                            body = NarrowToOut(mem.ReadBytes(p, n), wideOut);
                        }

                        if (prec >= 0 && body.Length > prec)
                        {
                            body = body[..prec];
                        }

                        numeric = false;
                        break;
                    }

                case 'n':
                    {
                        uint p = va.U32();
                        if (len == 1)
                        {
                            mem.Write16(p, (ushort)sb.Length);
                        }
                        else
                        {
                            mem.Write32(p, (uint)sb.Length);
                        }

                        continue;
                    }

                case 'f':
                case 'F':
                case 'e':
                case 'E':
                case 'g':
                case 'G':
                case 'a':
                case 'A':
                    {
                        double v = va.F64();
                        bool neg = double.IsNegative(v) && !double.IsNaN(v);
                        prefix = neg ? "-" : plus ? "+" : space ? " " : string.Empty;
                        if (double.IsNaN(v) || double.IsInfinity(v))
                        {
                            body = double.IsNaN(v) ? "nan" : "inf";
                            if (char.IsUpper(conv))
                            {
                                body = body.ToUpperInvariant();
                            }

                            numeric = false;
                        }
                        else
                        {
                            body = FormatDouble(Math.Abs(v), conv, prec, alt);
                        }

                        break;
                    }

                default:
                    sb.Append('%').Append(conv);
                    continue;
            }

            int total = prefix.Length + body.Length;
            if (width > total)
            {
                int pad = width - total;
                if (left)
                {
                    sb.Append(prefix).Append(body).Append(' ', pad);
                }
                else if ((zero && numeric && prec < 0) || (zero && numeric && "fFeEgGaA".Contains(conv)))
                {
                    sb.Append(prefix).Append('0', pad).Append(body);
                }
                else
                {
                    sb.Append(' ', pad).Append(prefix).Append(body);
                }
            }
            else
            {
                sb.Append(prefix).Append(body);
            }
        }

        return sb.ToString();
    }

    /// <summary>Formats a number like printf's %f, %e or %g (<paramref name="conv"/>); <paramref name="alt"/> is the '#' flag.</summary>
    /// <param name="v">Number to format.</param>
    /// <param name="conv">Conversion character: f, e or g; an upper-case E or G gives an upper-case exponent.</param>
    /// <param name="prec">Precision; negative = 6, the default.</param>
    /// <param name="alt">The '#' flag: keep the decimal point and trailing zeros.</param>
    /// <returns>The formatted number.</returns>
    public static string FormatDouble(double v, char conv, int prec, bool alt)
    {
        if (prec < 0)
        {
            prec = 6;
        }

        switch (char.ToLowerInvariant(conv))
        {
            case 'f':
                {
                    string s = v.ToString("F" + prec, Inv);
                    if (alt && prec == 0)
                    {
                        s += ".";
                    }

                    return s;
                }

            case 'e':
                return ExpFormat(v, prec, alt, char.IsUpper(conv));
            case 'g':
                {
                    int p = prec == 0 ? 1 : prec;
                    int x = 0;
                    if (v != 0)
                    {
                        string e = v.ToString("E" + (p - 1), Inv);
                        x = int.Parse(e[(e.IndexOf('E') + 1)..], Inv);
                    }

                    string r;
                    if (p > x && x >= -4)
                    {
                        r = v.ToString("F" + (p - 1 - x), Inv);
                    }
                    else
                    {
                        r = ExpFormat(v, p - 1, alt, char.IsUpper(conv));
                    }

                    if (!alt)
                    {
                        int ePos = r.IndexOfAny(['e', 'E']);
                        string mant = ePos >= 0 ? r[..ePos] : r, exp = ePos >= 0 ? r[ePos..] : string.Empty;
                        if (mant.Contains('.'))
                        {
                            mant = mant.TrimEnd('0').TrimEnd('.');
                        }

                        r = mant + exp;
                    }
                    else if (!r.Contains('.'))
                    {
                        r += ".";
                    }

                    return r;
                }

            default: // 'a'
                {
                    if (v == 0)
                    {
                        return char.IsUpper(conv) ? "0X0P+0" : "0x0p+0";
                    }

                    long bits = BitConverter.DoubleToInt64Bits(v);
                    int exp = (int)((bits >> 52) & 0x7FF);
                    long mant = bits & 0xFFFFFFFFFFFFF;
                    string lead = exp == 0 ? "0" : "1";
                    int e = exp == 0 ? -1022 : exp - 1023;
                    string hex = mant.ToString("x13").TrimEnd('0');
                    if (prec >= 0 && prec != 6)
                    {
                        hex = mant.ToString("x13")[..Math.Min(prec, 13)].PadRight(prec, '0');
                    }

                    string s = $"0x{lead}{(hex.Length > 0 || alt ? "." : string.Empty)}{hex}p{(e >= 0 ? "+" : string.Empty)}{e}";
                    return char.IsUpper(conv) ? s.ToUpperInvariant() : s;
                }
        }
    }

    // ------------------------------------------------------------------ scanf

    /// <summary>Creates an input that reads from a string (sscanf).</summary>
    /// <param name="s">Text to read.</param>
    /// <returns>The new input.</returns>
    public static ScanInput FromString(string s)
    {
        int pos = 0;
        return new ScanInput(() => pos < s.Length ? s[pos++] : -1, _ => pos--);
    }

    /// <summary>scanf. Input characters are ANSI bytes (0..255) when !wide, otherwise UTF-16.</summary>
    /// <param name="mem">Guest memory.</param>
    /// <param name="input">Source of the characters.</param>
    /// <param name="fmt">Format string.</param>
    /// <param name="va">Pointers to the variables that receive the values.</param>
    /// <param name="wide">The input is UTF-16 text instead of ANSI bytes.</param>
    /// <returns>Number of assigned variables, or -1 if the input ended before the first conversion.</returns>
    public static int Scanf(Memory mem, ScanInput input, string fmt, VaList va, bool wide)
    {
        int assigned = 0;
        bool anyInput = false;
        int i = 0;
        while (i < fmt.Length)
        {
            char f = fmt[i];
            if (char.IsWhiteSpace(f))
            {
                while (true)
                {
                    int c = input.Get();
                    if (c < 0)
                    {
                        break;
                    }

                    if (!char.IsWhiteSpace((char)c))
                    {
                        input.Unget(c);
                        break;
                    }
                }

                i++;
                continue;
            }

            if (f != '%')
            {
                int c = input.Get();
                if (c != f)
                {
                    if (c < 0 && !anyInput)
                    {
                        return -1;
                    }

                    input.Unget(c);
                    return assigned;
                }

                anyInput = true;
                i++;
                continue;
            }

            i++;
            if (i < fmt.Length && fmt[i] == '%')
            {
                SkipWs(input);
                int c = input.Get();
                if (c != '%')
                {
                    input.Unget(c);
                    return assigned;
                }

                i++;
                continue;
            }

            bool suppress = false;
            if (i < fmt.Length && fmt[i] == '*')
            {
                suppress = true;
                i++;
            }

            int width = 0;
            while (i < fmt.Length && char.IsAsciiDigit(fmt[i]))
            {
                width = (width * 10) + (fmt[i] - '0');
                i++;
            }

            int len = 0; // 1=h 2=hh 3=l 4=ll 5=L 6=w
            while (i < fmt.Length)
            {
                char l = fmt[i];
                if (l == 'h')
                {
                    len = len == 1 ? 2 : 1;
                    i++;
                }
                else if (l == 'l')
                {
                    len = len == 3 ? 4 : 3;
                    i++;
                }
                else if (l == 'L')
                {
                    len = 5;
                    i++;
                }
                else if (l == 'w')
                {
                    len = 6;
                    i++;
                }
                else if (l == 'I' && i + 2 < fmt.Length && fmt[i + 1] == '6' && fmt[i + 2] == '4')
                {
                    len = 4;
                    i += 3;
                }
                else if (l == 'z' || l == 't' || l == 'j')
                {
                    if (l == 'j')
                    {
                        len = 4;
                    }

                    i++;
                }
                else
                {
                    break;
                }
            }

            if (i >= fmt.Length)
            {
                break;
            }

            char conv = fmt[i++];
            if (width == 0)
            {
                width = int.MaxValue;
            }

            switch (conv)
            {
                case 'd':
                case 'i':
                case 'u':
                case 'o':
                case 'x':
                case 'X':
                    {
                        SkipWs(input);
                        var tok = new StringBuilder();
                        int c = input.Get();
                        if (c < 0)
                        {
                            return anyInput || assigned > 0 ? assigned : -1;
                        }

                        if ((c == '-' || c == '+') && tok.Length < width)
                        {
                            tok.Append((char)c);
                            c = input.Get();
                        }

                        int radix = conv switch { 'o' => 8, 'x' or 'X' => 16, 'i' => 0, _ => 10 };
                        if ((radix == 16 || radix == 0) && c == '0' && tok.Length < width)
                        {
                            int c2 = input.Get();
                            if ((c2 == 'x' || c2 == 'X') && tok.Length + 1 < width)
                            {
                                radix = 16;
                                c = input.Get();
                            }
                            else
                            {
                                input.Unget(c2);
                                if (radix == 0)
                                {
                                    radix = 8;
                                }

                                tok.Append('0');
                                c = input.Get();
                            }
                        }

                        if (radix == 0)
                        {
                            radix = 10;
                        }

                        while (c >= 0 && tok.Length < width && IsDigit((char)c, radix))
                        {
                            tok.Append((char)c);
                            c = input.Get();
                        }

                        input.Unget(c);
                        string t = tok.ToString();
                        if (t.Length == 0 || t == "-" || t == "+")
                        {
                            return assigned;
                        }

                        anyInput = true;
                        bool neg = t.StartsWith('-');
                        string digits = t.TrimStart('-', '+');
                        ulong mag = 0;
                        foreach (char d in digits)
                        {
                            mag = unchecked((mag * (ulong)radix) + (ulong)HexVal(d));
                        }

                        ulong val = neg ? unchecked(0 - mag) : mag;
                        if (!suppress)
                        {
                            uint p = va.U32();
                            if (len == 2)
                            {
                                mem.Write8(p, (byte)val);
                            }
                            else if (len == 1)
                            {
                                mem.Write16(p, (ushort)val);
                            }
                            else if (len == 4)
                            {
                                mem.Write64(p, val);
                            }
                            else
                            {
                                mem.Write32(p, (uint)val);
                            }

                            assigned++;
                        }

                        break;
                    }

                case 'f':
                case 'e':
                case 'g':
                case 'E':
                case 'G':
                case 'a':
                case 'F':
                    {
                        SkipWs(input);
                        var tok = new StringBuilder();
                        int c = input.Get();
                        if (c < 0)
                        {
                            return anyInput || assigned > 0 ? assigned : -1;
                        }

                        if (c == '-' || c == '+')
                        {
                            tok.Append((char)c);
                            c = input.Get();
                        }

                        bool seenExp = false, seenDot = false;
                        while (c >= 0 && tok.Length < width)
                        {
                            char ch = (char)c;
                            if (char.IsAsciiDigit(ch))
                            {
                                tok.Append(ch);
                            }
                            else if (ch == '.' && !seenDot && !seenExp)
                            {
                                seenDot = true;
                                tok.Append(ch);
                            }
                            else if ((ch == 'e' || ch == 'E') && !seenExp && tok.Length > 0)
                            {
                                seenExp = true;
                                tok.Append(ch);
                                c = input.Get();
                                if (c == '-' || c == '+')
                                {
                                    tok.Append((char)c);
                                }
                                else
                                {
                                    continue;
                                }
                            }
                            else if (tok.Length <= 1 && "iInN".Contains(ch))
                            {
                                // inf / nan
                                tok.Append(ch);
                                for (int k = 0; k < 7; k++)
                                {
                                    int c3 = input.Get();
                                    if (c3 < 0 || !char.IsLetter((char)c3))
                                    {
                                        input.Unget(c3);
                                        break;
                                    }

                                    tok.Append((char)c3);
                                }

                                c = -2;
                                break;
                            }
                            else
                            {
                                break;
                            }

                            c = input.Get();
                        }

                        if (c != -2)
                        {
                            input.Unget(c);
                        }

                        if (!TryParseDouble(tok.ToString(), out double v))
                        {
                            return assigned;
                        }

                        anyInput = true;
                        if (!suppress)
                        {
                            uint p = va.U32();
                            if (len == 3 || len == 5)
                            {
                                mem.Write64(p, BitConverter.DoubleToUInt64Bits(v));
                            }
                            else
                            {
                                mem.Write32(p, BitConverter.SingleToUInt32Bits((float)v));
                            }

                            assigned++;
                        }

                        break;
                    }

                case 's':
                case 'S':
                case 'c':
                case 'C':
                case '[':
                    {
                        bool wideDst = len == 3 || len == 6 || (len != 1 && ((conv == 'S' || conv == 'C') ? !wide : wide));
                        Func<int, bool> accept;
                        if (conv == '[')
                        {
                            bool neg = false;
                            var set = new HashSet<char>();
                            if (i < fmt.Length && fmt[i] == '^')
                            {
                                neg = true;
                                i++;
                            }

                            if (i < fmt.Length && fmt[i] == ']')
                            {
                                set.Add(']');
                                i++;
                            }

                            while (i < fmt.Length && fmt[i] != ']')
                            {
                                if (i + 2 < fmt.Length && fmt[i + 1] == '-' && fmt[i + 2] != ']')
                                {
                                    for (char x = fmt[i]; x <= fmt[i + 2]; x++)
                                    {
                                        set.Add(x);
                                    }

                                    i += 3;
                                }
                                else
                                {
                                    set.Add(fmt[i++]);
                                }
                            }

                            i++;
                            accept = c => set.Contains((char)c) != neg;
                        }
                        else if (conv == 's' || conv == 'S')
                        {
                            SkipWs(input);
                            accept = c => !char.IsWhiteSpace((char)c);
                        }
                        else
                        {
                            if (width == int.MaxValue)
                            {
                                width = 1;
                            }

                            accept = _ => true;
                        }

                        var chars = new StringBuilder();
                        int ch;
                        while (chars.Length < width && (ch = input.Get()) >= 0)
                        {
                            if (!accept(ch))
                            {
                                input.Unget(ch);
                                break;
                            }

                            chars.Append((char)ch);
                        }

                        if (chars.Length == 0)
                        {
                            return anyInput || assigned > 0 ? assigned : (input.Peek() < 0 ? -1 : assigned);
                        }

                        if ((conv == 'c' || conv == 'C') && chars.Length < width && width != int.MaxValue && chars.Length == 0)
                        {
                            return assigned;
                        }

                        anyInput = true;
                        if (!suppress)
                        {
                            uint p = va.U32();
                            string s = chars.ToString();
                            bool term = conv != 'c' && conv != 'C';
                            if (wideDst)
                            {
                                string u = wide ? s : Emulator.Ansi.GetString(Encoding.Latin1.GetBytes(s));
                                mem.WriteUtf16(p, u, term);
                            }
                            else
                            {
                                byte[] b = wide ? Emulator.Ansi.GetBytes(s) : Encoding.Latin1.GetBytes(s);
                                mem.Write(p, b);
                                if (term)
                                {
                                    mem.Write8(p + (uint)b.Length, 0);
                                }
                            }

                            assigned++;
                        }

                        break;
                    }

                case 'n':
                    if (!suppress)
                    {
                        mem.Write32(va.U32(), (uint)input.Consumed);
                    }

                    break;
                case 'p':
                    {
                        SkipWs(input);
                        var tok = new StringBuilder();
                        int c;
                        while ((c = input.Get()) >= 0 && IsDigit((char)c, 16))
                        {
                            tok.Append((char)c);
                        }

                        input.Unget(c);
                        if (tok.Length == 0)
                        {
                            return assigned;
                        }

                        if (!suppress)
                        {
                            mem.Write32(va.U32(), Convert.ToUInt32(tok.ToString(), 16));
                            assigned++;
                        }

                        break;
                    }

                default:
                    return assigned;
            }
        }

        return assigned;
    }

    /// <summary>Parses a complete number as the C runtime does, including "inf" and "nan" with an optional sign.</summary>
    /// <param name="s">Text of the number; white space around it is ignored.</param>
    /// <param name="v">Receives the number.</param>
    /// <returns>True if the text is a valid number.</returns>
    public static bool TryParseDouble(string s, out double v)
    {
        string t = s.Trim().ToLowerInvariant();
        bool neg = t.StartsWith('-');
        string m = t.TrimStart('-', '+');
        if (m.StartsWith("inf"))
        {
            v = neg ? double.NegativeInfinity : double.PositiveInfinity;
            return true;
        }

        if (m.StartsWith("nan"))
        {
            v = double.NaN;
            return true;
        }

        return double.TryParse(t, NumberStyles.Float, Inv, out v);
    }

    /// <summary>Parses the number at the start of a text (strtod).</summary>
    /// <param name="s">Text that starts with a number, possibly after white space.</param>
    /// <returns>The value and the number of characters consumed (0 = no number).</returns>
    public static (double Value, int Consumed) ParseDoublePrefix(string s)
    {
        int i = 0;
        while (i < s.Length && char.IsWhiteSpace(s[i]))
        {
            i++;
        }

        int start = i;
        if (i < s.Length && (s[i] == '+' || s[i] == '-'))
        {
            i++;
        }

        string rest = s[i..].ToLowerInvariant();
        if (rest.StartsWith("infinity"))
        {
            i += 8;
            return (s[start] == '-' ? double.NegativeInfinity : double.PositiveInfinity, i);
        }

        if (rest.StartsWith("inf"))
        {
            i += 3;
            return (s[start] == '-' ? double.NegativeInfinity : double.PositiveInfinity, i);
        }

        if (rest.StartsWith("nan"))
        {
            i += 3;
            return (double.NaN, i);
        }

        if (rest.StartsWith("0x"))
        {
            int j = i + 2;
            double val = 0;
            bool any = false;
            while (j < s.Length && char.IsAsciiHexDigit(s[j]))
            {
                val = (val * 16) + HexVal(s[j]);
                j++;
                any = true;
            }

            if (j < s.Length && s[j] == '.')
            {
                j++;
                double sc = 1.0 / 16;
                while (j < s.Length && char.IsAsciiHexDigit(s[j]))
                {
                    val += HexVal(s[j]) * sc;
                    sc /= 16;
                    j++;
                    any = true;
                }
            }

            if (any && j < s.Length && (s[j] == 'p' || s[j] == 'P'))
            {
                int k = j + 1;
                bool eneg = false;
                if (k < s.Length && (s[k] == '+' || s[k] == '-'))
                {
                    eneg = s[k] == '-';
                    k++;
                }

                int e = 0;
                bool ed = false;
                while (k < s.Length && char.IsAsciiDigit(s[k]))
                {
                    e = (e * 10) + (s[k] - '0');
                    k++;
                    ed = true;
                }

                if (ed)
                {
                    val = Math.ScaleB(val, eneg ? -e : e);
                    j = k;
                }
            }

            if (any)
            {
                return (s[start] == '-' ? -val : val, j);
            }
        }

        int digits = 0;
        while (i < s.Length && char.IsAsciiDigit(s[i]))
        {
            i++;
            digits++;
        }

        if (i < s.Length && s[i] == '.')
        {
            i++;
            while (i < s.Length && char.IsAsciiDigit(s[i]))
            {
                i++;
                digits++;
            }
        }

        if (digits == 0)
        {
            return (0, 0);
        }

        if (i < s.Length && (s[i] == 'e' || s[i] == 'E'))
        {
            int k = i + 1;
            if (k < s.Length && (s[k] == '+' || s[k] == '-'))
            {
                k++;
            }

            if (k < s.Length && char.IsAsciiDigit(s[k]))
            {
                while (k < s.Length && char.IsAsciiDigit(s[k]))
                {
                    k++;
                }

                i = k;
            }
        }

        double.TryParse(s[start..i], NumberStyles.Float, Inv, out double r);
        return (r, i);
    }

    // ------------------------------------------------------------------ private helpers

    private static string NarrowToOut(byte[] bytes, bool wideOut) =>
        wideOut ? Emulator.Ansi.GetString(bytes) : Encoding.Latin1.GetString(bytes);

    private static string WideToOut(string s, bool wideOut) =>
        wideOut ? s : Encoding.Latin1.GetString(Emulator.Ansi.GetBytes(s));

    private static string IntDigits(ulong v, int radix, bool upper, int prec)
    {
        string d;
        if (prec == 0 && v == 0)
        {
            d = string.Empty;
        }
        else
        {
            d = radix switch
            {
                10 => v.ToString(Inv),
                16 => upper ? v.ToString("X") : v.ToString("x"),
                _ => Convert.ToString((long)v, radix),
            };
        }

        if (prec > d.Length)
        {
            d = new string('0', prec - d.Length) + d;
        }

        return d;
    }

    private static string ExpFormat(double v, int prec, bool alt, bool upper)
    {
        string s = v.ToString((upper ? "E" : "e") + prec, Inv); // e.g. 1.234560e+003
        int ePos = s.IndexOfAny(['e', 'E']);
        string mant = s[..ePos];
        int exp = int.Parse(s[(ePos + 1)..], Inv);
        if (alt && prec == 0)
        {
            mant += ".";
        }

        return mant + (upper ? "E" : "e") + (exp < 0 ? "-" : "+") + Math.Abs(exp).ToString("00");
    }

    private static void SkipWs(ScanInput input)
    {
        while (true)
        {
            int c = input.Get();
            if (c < 0)
            {
                return;
            }

            if (!char.IsWhiteSpace((char)c))
            {
                input.Unget(c);
                return;
            }
        }
    }

    private static bool IsDigit(char c, int radix) => radix switch
    {
        8 => c >= '0' && c <= '7',
        16 => char.IsAsciiHexDigit(c),
        _ => char.IsAsciiDigit(c),
    };

    private static int HexVal(char c) => c <= '9' ? c - '0' : (char.ToLowerInvariant(c) - 'a' + 10);

    /// <summary>Character source for scanf that counts the consumed characters and can take characters back.</summary>
    /// <param name="get">Returns the next character, or a negative value at the end of the input.</param>
    /// <param name="unget">Puts a character back.</param>
    public sealed class ScanInput(Func<int> get, Action<int> unget)
    {
        /// <summary>Number of characters consumed so far (the value stored by %n).</summary>
        public int Consumed;

        /// <summary>Consumes the next character.</summary>
        /// <returns>The character, or a negative value at the end of the input.</returns>
        public int Get()
        {
            int c = get();
            if (c >= 0)
            {
                this.Consumed++;
            }

            return c;
        }

        /// <summary>Puts the last character back (ignored for the negative end marker).</summary>
        /// <param name="c">The character returned by <see cref="Get"/>.</param>
        public void Unget(int c)
        {
            if (c >= 0)
            {
                unget(c);
                this.Consumed--;
            }
        }

        /// <summary>Looks at the next character without consuming it.</summary>
        /// <returns>The character, or a negative value at the end of the input.</returns>
        public int Peek()
        {
            int c = get();
            if (c >= 0)
            {
                unget(c);
            }

            return c;
        }
    }
}
