using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>kernel32.dll: strings, character types and code pages.</summary>
public static partial class Kernel32
{
    public static Encoding CpEncoding(uint cp) => cp switch
    {
        0 or 3 => Emulator.Ansi, // CP_ACP, CP_THREAD_ACP
        1 => ConsoleIO.Enc(437), // CP_OEMCP
        2 => Emulator.Ansi, // CP_MACCP
        _ => ConsoleIO.Enc(cp),
    };

    public static ushort CType1(char c)
    {
        ushort f = 0;
        if (char.IsUpper(c))
        {
            f |= 1;
        }

        if (char.IsLower(c))
        {
            f |= 2;
        }

        if (char.IsDigit(c) && c < 128)
        {
            f |= 4;
        }

        if (char.IsWhiteSpace(c))
        {
            f |= 8;
        }

        if (char.IsPunctuation(c) || char.IsSymbol(c))
        {
            f |= 0x10;
        }

        if (char.IsControl(c))
        {
            f |= 0x20;
        }

        if (c == ' ' || c == '\t')
        {
            f |= 0x40;
        }

        if (char.IsAsciiHexDigit(c))
        {
            f |= 0x80;
        }

        if (char.IsLetter(c))
        {
            f |= 0x100;
        }

        if (c != 0 || true)
        {
            f |= 0x200;
        }

        return f;
    }

    public static string MapString(uint flags, string s) => (flags & 0x200) != 0 ? s.ToUpperInvariant() : (flags & 0x100) != 0 ? s.ToLowerInvariant() : s;

    public static int LCMapW(uint flags, uint src, int len, uint dst, int dstLen)
    {
        string s = len < 0 ? M.ReadUtf16(src) + "\0" : M.ReadUtf16(src, len).PadRight(len, '\0');
        if ((flags & 0x400) != 0)
        {
            // LCMAP_SORTKEY: simple byte sequence
            var key = Encoding.BigEndianUnicode.GetBytes(s.ToUpperInvariant().TrimEnd('\0')).Concat(new byte[] { 0 }).ToArray();
            if (dstLen == 0)
            {
                return key.Length;
            }

            M.Write(dst, key.AsSpan(0, Math.Min(key.Length, dstLen)));
            return key.Length;
        }

        string r = MapString(flags, s);
        if (dstLen == 0)
        {
            return r.Length;
        }

        if (r.Length > dstLen)
        {
            E.LastError = ERROR_INSUFFICIENT_BUFFER;
            return 0;
        }

        M.WriteUtf16(dst, r, false);
        return r.Length;
    }

    public static int Cmp3(string a, string b, uint flags)
    {
        var opt = (flags & 1) != 0 ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        int r = string.Compare(a, b, opt);
        return r < 0 ? 1 : r > 0 ? 3 : 2;
    }

    public static string ReadW(uint p, int n) => n < 0 ? M.ReadUtf16(p) : M.ReadUtf16(p, n);

    public static string ReadA(uint p, int n) => n < 0 ? A(p) : Emulator.Ansi.GetString(M.ReadBytes(p, n)).Split('\0')[0];

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static int CompareStringA(uint lcid, uint flags, uint a, int na, uint b, int nb) => Cmp3(ReadA(a, na), ReadA(b, nb), flags);

    [Export]
    public static int CompareStringEx(uint name, uint flags, uint a, int na, uint b, int nb, uint ver, uint res, uint param) => Cmp3(ReadW(a, na), ReadW(b, nb), flags);

    [Export]
    public static int CompareStringOrdinal(uint a, int na, uint b, int nb, bool ignoreCase) => Cmp3(ReadW(a, na), ReadW(b, nb), ignoreCase ? 1u : 0u);

    [Export]
    public static int CompareStringW(uint lcid, uint flags, uint a, int na, uint b, int nb) => Cmp3(ReadW(a, na), ReadW(b, nb), flags);

    [Export]
    public static uint GetACP() => 1252;

    [Export]
    public static bool GetCPInfo(uint cp, uint p)
    {
        M.Fill(p, 0, 20);
        M.Write32(p, cp == 65001 ? 4u : 1u);
        M.Write8(p + 4, (byte)'?');
        return true;
    }

    [Export]
    public static bool GetCPInfoExA(uint cp, uint flags, uint p)
    {
        GetCPInfo(cp, p);
        M.Write16(p + 20, '?');
        M.Write32(p + 24, cp == 0 ? 1252 : cp);
        return true;
    }

    [Export]
    public static bool GetCPInfoExW(uint cp, uint flags, uint p)
    {
        GetCPInfo(cp, p);
        M.Write16(p + 20, '?');
        M.Write32(p + 24, cp == 0 ? 1252 : cp);
        return true;
    }

    [Export]
    public static uint GetOEMCP() => 437;

    [Export]
    public static bool GetStringTypeA(uint lcid, uint type, uint src, int len, uint dst)
    {
        string s = len < 0 ? A(src) + "\0" : Emulator.Ansi.GetString(M.ReadBytes(src, len));
        for (int i = 0; i < s.Length; i++)
        {
            M.Write16(dst + ((uint)i * 2), type == 1 ? CType1(s[i]) : (ushort)0);
        }

        return true;
    }

    [Export]
    public static bool GetStringTypeExA(uint lcid, uint type, uint src, int len, uint dst) => GetStringTypeA(lcid, type, src, len, dst);

    [Export]
    public static bool GetStringTypeExW(uint lcid, uint type, uint src, int len, uint dst) => GetStringTypeW(type, src, len, dst);

    [Export]
    public static bool GetStringTypeW(uint type, uint src, int len, uint dst)
    {
        string s = len < 0 ? M.ReadUtf16(src) + "\0" : M.ReadUtf16(src, len).PadRight(len, '\0');
        for (int i = 0; i < s.Length; i++)
        {
            M.Write16(dst + ((uint)i * 2), type == 1 ? CType1(s[i]) : (ushort)0);
        }

        return true;
    }

    [Export]
    public static bool IsDBCSLeadByte(uint b) => false;

    [Export]
    public static bool IsDBCSLeadByteEx(uint cp, uint b) => false;

    [Export]
    public static bool IsValidCodePage(uint cp) => cp is 437 or 850 or 1250 or 1251 or 1252 or 20127 or 28591 or 65001 or 1200 or 932 or 936;

    [Export]
    public static int LCMapStringA(uint lcid, uint flags, uint src, int len, uint dst, int dstLen)
    {
        string s = len < 0 ? A(src) + "\0" : Emulator.Ansi.GetString(M.ReadBytes(src, len));
        var b = Emulator.Ansi.GetBytes(MapString(flags, s));
        if (dstLen == 0)
        {
            return b.Length;
        }

        if (b.Length > dstLen)
        {
            E.LastError = ERROR_INSUFFICIENT_BUFFER;
            return 0;
        }

        M.Write(dst, b);
        return b.Length;
    }

    [Export]
    public static int LCMapStringEx(uint name, uint flags, uint src, int len, uint dst, int dstLen, uint ver, uint res, uint sort) => LCMapW(flags, src, len, dst, dstLen);

    [Export]
    public static int LCMapStringW(uint lcid, uint flags, uint src, int len, uint dst, int dstLen) => LCMapW(flags, src, len, dst, dstLen);

    [Export]
    public static uint lstrcatA(uint d, uint s)
    {
        lstrcpyA(d + (uint)M.StrLen(d), s);
        return d;
    }

    [Export]
    public static uint lstrcatW(uint d, uint s)
    {
        M.WriteUtf16(d + ((uint)M.WcsLen(d) * 2), U(s));
        return d;
    }

    [Export]
    public static int lstrcmpA(uint a, uint b) => Math.Sign(string.CompareOrdinal(A(a), A(b)));

    [Export]
    public static int lstrcmpiA(uint a, uint b) => Math.Sign(string.Compare(A(a), A(b), StringComparison.OrdinalIgnoreCase));

    [Export]
    public static int lstrcmpiW(uint a, uint b) => Math.Sign(string.Compare(U(a), U(b), StringComparison.OrdinalIgnoreCase));

    [Export]
    public static int lstrcmpW(uint a, uint b) => Math.Sign(string.CompareOrdinal(U(a), U(b)));

    [Export]
    public static uint lstrcpyA(uint d, uint s)
    {
        M.Write(d, M.ReadBytes(s, M.StrLen(s) + 1));
        return d;
    }

    [Export]
    public static uint lstrcpynA(uint d, uint s, int n)
    {
        if (n <= 0)
        {
            return d;
        }

        int len = Math.Min(M.StrLen(s), n - 1);
        M.Write(d, M.ReadBytes(s, len));
        M.Write8(d + (uint)len, 0);
        return d;
    }

    [Export]
    public static uint lstrcpynW(uint d, uint s, int n)
    {
        if (n <= 0)
        {
            return d;
        }

        string str = U(s);
        if (str.Length > n - 1)
        {
            str = str[..(n - 1)];
        }

        M.WriteUtf16(d, str);
        return d;
    }

    [Export]
    public static uint lstrcpyW(uint d, uint s)
    {
        M.WriteUtf16(d, U(s));
        return d;
    }

    // lstr*
    [Export]
    public static int lstrlenA(uint p) => p == 0 ? 0 : M.StrLen(p);

    [Export]
    public static int lstrlenW(uint p) => p == 0 ? 0 : M.WcsLen(p);

    [Export]
    public static int MultiByteToWideChar(uint cp, uint flags, uint src, int srcLen, uint dst, int dstLen)
    {
        byte[] bytes;
        if (srcLen < 0)
        {
            int n = M.StrLen(src);
            bytes = M.ReadBytes(src, n + 1);
        }
        else
        {
            bytes = M.ReadBytes(src, srcLen);
        }

        string s = CpEncoding(cp).GetString(bytes);
        if (dstLen == 0)
        {
            return s.Length;
        }

        if (s.Length > dstLen)
        {
            E.LastError = ERROR_INSUFFICIENT_BUFFER;
            return 0;
        }

        M.WriteUtf16(dst, s, false);
        return s.Length;
    }

    [Export]
    public static int WideCharToMultiByte(uint cp, uint flags, uint src, int srcLen, uint dst, int dstLen, uint defChar, uint usedDef)
    {
        string s = srcLen < 0 ? M.ReadUtf16(src) + "\0" : M.ReadUtf16(src, srcLen).PadRight(srcLen, '\0');
        var enc = CpEncoding(cp);
        byte[] bytes;
        bool used = false;
        if (enc is UTF8Encoding)
        {
            bytes = enc.GetBytes(s);
        }
        else
        {
            var e2 = (Encoding)enc.Clone();
            e2.EncoderFallback = new EncoderReplacementFallback(defChar != 0 ? ((char)M.Read8(defChar)).ToString() : "?");
            bytes = e2.GetBytes(s);
            used = e2.GetString(bytes) != s;
        }

        if (usedDef != 0)
        {
            M.Write32(usedDef, used ? 1u : 0u);
        }

        if (dstLen == 0)
        {
            return bytes.Length;
        }

        if (bytes.Length > dstLen)
        {
            E.LastError = ERROR_INSUFFICIENT_BUFFER;
            return 0;
        }

        M.Write(dst, bytes);
        return bytes.Length;
    }
}
