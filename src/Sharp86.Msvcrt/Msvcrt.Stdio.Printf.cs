using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>msvcrt.dll: formatted output.</summary>
public static partial class Msvcrt
{
    public static string Fmt(uint fmt, VaList va, bool wide) => CFormat.Printf(M, wide ? U(fmt) : M.ReadAnsi(fmt), va, wide);

    public static int SPrintf(uint buf, uint count, string s, bool standardSnprintf)
    {
        var b = Latin1.GetBytes(s);
        if (count == uint.MaxValue)
        {
            M.Write(buf, b);
            M.Write8(buf + (uint)b.Length, 0);
            return b.Length;
        }

        if (buf == 0 || count == 0)
        {
            return standardSnprintf ? b.Length : (count == 0 && buf == 0 ? b.Length : -1);
        }

        if (b.Length < count)
        {
            M.Write(buf, b);
            M.Write8(buf + (uint)b.Length, 0);
            return b.Length;
        }

        // truncate
        M.Write(buf, b.AsSpan(0, (int)count - (standardSnprintf ? 1 : 0)));
        if (standardSnprintf)
        {
            M.Write8(buf + count - 1, 0);
            return b.Length;
        }

        return b.Length == count ? b.Length : -1;
    }

    public static int SWPrintf(uint buf, uint count, string s, bool standard)
    {
        if (count == uint.MaxValue)
        {
            M.WriteUtf16(buf, s);
            return s.Length;
        }

        if (buf == 0 || count == 0)
        {
            return standard ? s.Length : -1;
        }

        if (s.Length < count)
        {
            M.WriteUtf16(buf, s);
            return s.Length;
        }

        M.WriteUtf16(buf, s[..((int)count - (standard ? 1 : 0))], standard);
        return standard ? s.Length : (s.Length == count ? s.Length : -1);
    }

    public static string FmtStr(uint fmt, bool wide) => wide ? U(fmt) : M.ReadAnsi(fmt);

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static int fprintf(ApiCall c, uint f, uint fmt) => WriteString(f, Fmt(fmt, c.Args(2), false), false);

    [Export]
    public static int fprintf_s(ApiCall c, uint f, uint fmt) => fprintf(c, f, fmt);

    [Export]
    public static int fwprintf(ApiCall c, uint f, uint fmt) => WriteString(f, Fmt(fmt, c.Args(2), true), true);

    [Export]
    public static int printf(ApiCall c, uint fmt) => WriteString(StdoutFile, Fmt(fmt, c.Args(1), false), false);

    [Export]
    public static int printf_s(ApiCall c, uint fmt) => printf(c, fmt);

    [Export]
    public static int snprintf(ApiCall c, uint buf, uint n, uint fmt) => SPrintf(buf, n, Fmt(fmt, c.Args(3), false), true);

    [Export]
    public static int sprintf(ApiCall c, uint buf, uint fmt) => SPrintf(buf, uint.MaxValue, Fmt(fmt, c.Args(2), false), false);

    [Export]
    public static int sprintf_s(ApiCall c, uint buf, uint size, uint fmt) => SPrintf(buf, size, Fmt(fmt, c.Args(3), false), true);

    // msvcrt: swprintf without length parameter (old Microsoft signature)
    [Export]
    public static int swprintf(ApiCall c, uint buf, uint fmt) => SWPrintf(buf, uint.MaxValue, Fmt(fmt, c.Args(2), true), false);

    [Export]
    public static int swprintf_s(ApiCall c, uint buf, uint size, uint fmt) => SWPrintf(buf, size, Fmt(fmt, c.Args(3), true), true);

    [Export]
    public static int vfprintf(uint f, uint fmt, uint va) => WriteString(f, Fmt(fmt, new VaList(M, va), false), false);

    [Export]
    public static int vfprintf_s(uint f, uint fmt, uint va) => vfprintf(f, fmt, va);

    [Export]
    public static int vfwprintf(uint f, uint fmt, uint va) => WriteString(f, Fmt(fmt, new VaList(M, va), true), true);

    [Export]
    public static int vprintf(uint fmt, uint va) => WriteString(StdoutFile, Fmt(fmt, new VaList(M, va), false), false);

    [Export]
    public static int vsnprintf(uint buf, uint n, uint fmt, uint va) => SPrintf(buf, n, Fmt(fmt, new VaList(M, va), false), true);

    [Export]
    public static int vsprintf(uint buf, uint fmt, uint va) => SPrintf(buf, uint.MaxValue, Fmt(fmt, new VaList(M, va), false), false);

    [Export]
    public static int vsprintf_s(uint buf, uint size, uint fmt, uint va) => SPrintf(buf, size, Fmt(fmt, new VaList(M, va), false), true);

    [Export]
    public static int vswprintf(uint buf, uint fmt, uint va) => SWPrintf(buf, uint.MaxValue, Fmt(fmt, new VaList(M, va), true), false);

    [Export]
    public static int vswprintf_s(uint buf, uint size, uint fmt, uint va) => SWPrintf(buf, size, Fmt(fmt, new VaList(M, va), true), true);

    [Export]
    public static int vwprintf(uint fmt, uint va) => WriteString(StdoutFile, Fmt(fmt, new VaList(M, va), true), true);

    [Export]
    public static int wprintf(ApiCall c, uint fmt) => WriteString(StdoutFile, Fmt(fmt, c.Args(1), true), true);

    [Export]
    public static int _printf_l(ApiCall c, uint fmt, uint loc) => WriteString(StdoutFile, Fmt(fmt, c.Args(2), false), false);

    [Export]
    public static int _scprintf(ApiCall c, uint fmt) => Fmt(fmt, c.Args(1), false).Length;

    [Export]
    public static int _scwprintf(ApiCall c, uint fmt) => Fmt(fmt, c.Args(1), true).Length;

    [Export]
    public static int _snprintf(ApiCall c, uint buf, uint n, uint fmt) => SPrintf(buf, n, Fmt(fmt, c.Args(3), false), false);

    [Export]
    public static int _snprintf_s(ApiCall c, uint buf, uint size, uint n, uint fmt) => SPrintf(buf, Math.Min(size, n == 0xFFFFFFFF ? size : n + 1), Fmt(fmt, c.Args(4), false), true);

    [Export]
    public static int _snwprintf(ApiCall c, uint buf, uint n, uint fmt) => SWPrintf(buf, n, Fmt(fmt, c.Args(3), true), false);

    [Export]
    public static int _snwprintf_s(ApiCall c, uint buf, uint size, uint n, uint fmt) => SWPrintf(buf, Math.Min(size, n == 0xFFFFFFFF ? size : n + 1), Fmt(fmt, c.Args(4), true), true);

    [Export]
    public static int _swprintf(ApiCall c, uint buf, uint fmt) => swprintf(c, buf, fmt);

    [Export]
    public static int _vscprintf(uint fmt, uint va) => Fmt(fmt, new VaList(M, va), false).Length;

    [Export]
    public static int _vscwprintf(uint fmt, uint va) => Fmt(fmt, new VaList(M, va), true).Length;

    [Export]
    public static int _vsnprintf(uint buf, uint n, uint fmt, uint va) => SPrintf(buf, n, Fmt(fmt, new VaList(M, va), false), false);

    [Export]
    public static int _vsnprintf_s(uint buf, uint size, uint n, uint fmt, uint va) => SPrintf(buf, Math.Min(size, n == 0xFFFFFFFF ? size : n + 1), Fmt(fmt, new VaList(M, va), false), true);

    [Export]
    public static int _vsnwprintf(uint buf, uint n, uint fmt, uint va) => SWPrintf(buf, n, Fmt(fmt, new VaList(M, va), true), false);

    [Export]
    public static int _vsnwprintf_s(uint buf, uint size, uint n, uint fmt, uint va) => SWPrintf(buf, Math.Min(size, n == 0xFFFFFFFF ? size : n + 1), Fmt(fmt, new VaList(M, va), true), true);

    [Export]
    public static int _vswprintf(uint buf, uint fmt, uint va) => vswprintf(buf, fmt, va);
}
