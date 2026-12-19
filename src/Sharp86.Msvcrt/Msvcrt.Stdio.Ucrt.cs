using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: the printf/scanf entry points of the universal C runtime.</content>
public static partial class Msvcrt
{
    // UCRT (Visual Studio 2015+): all printf variants go through these functions
    [Export]
    public static int __stdio_common_vfprintf(ulong opts, uint f, uint fmt, uint loc, uint va) => WriteString(f, Fmt(fmt, new VaList(M, va), false), false);

    [Export]
    public static int __stdio_common_vfprintf_p(ulong opts, uint f, uint fmt, uint loc, uint va) => WriteString(f, Fmt(fmt, new VaList(M, va), false), false);

    [Export]
    public static int __stdio_common_vfprintf_s(ulong opts, uint f, uint fmt, uint loc, uint va) => WriteString(f, Fmt(fmt, new VaList(M, va), false), false);

    [Export]
    public static int __stdio_common_vfscanf(ulong opts, uint f, uint fmt, uint loc, uint va) => CFormat.Scanf(M, FileInput(f), FmtStr(fmt, false), new VaList(M, va), false);

    [Export]
    public static int __stdio_common_vfwprintf(ulong opts, uint f, uint fmt, uint loc, uint va) => WriteString(f, Fmt(fmt, new VaList(M, va), true), true);

    [Export]
    public static int __stdio_common_vfwprintf_s(ulong opts, uint f, uint fmt, uint loc, uint va) => WriteString(f, Fmt(fmt, new VaList(M, va), true), true);

    [Export]
    public static int __stdio_common_vfwscanf(ulong opts, uint f, uint fmt, uint loc, uint va) => CFormat.Scanf(M, FileInput(f), FmtStr(fmt, true), new VaList(M, va), true);

    [Export]
    public static int __stdio_common_vsnprintf_s(ulong opts, uint buf, uint size, uint n, uint fmt, uint loc, uint va) => SPrintf(buf, Math.Min(size, n == 0xFFFFFFFF ? size : n + 1), Fmt(fmt, new VaList(M, va), false), true);

    [Export]
    public static int __stdio_common_vsnwprintf_s(ulong opts, uint buf, uint size, uint n, uint fmt, uint loc, uint va) => SWPrintf(buf, Math.Min(size, n == 0xFFFFFFFF ? size : n + 1), Fmt(fmt, new VaList(M, va), true), true);

    [Export]
    public static int __stdio_common_vsprintf(ulong opts, uint buf, uint n, uint fmt, uint loc, uint va)
    {
        string s = Fmt(fmt, new VaList(M, va), false);
        bool standard = (opts & 2) != 0; // _CRT_INTERNAL_PRINTF_STANDARD_SNPRINTF_BEHAVIOR
        if (buf == 0)
        {
            return Latin1.GetByteCount(s);
        }

        int r = SPrintf(buf, n, s, true);
        return standard || s.Length < n ? r : -1;
    }

    [Export]
    public static int __stdio_common_vsprintf_s(ulong opts, uint buf, uint n, uint fmt, uint loc, uint va) => SPrintf(buf, n, Fmt(fmt, new VaList(M, va), false), true);

    [Export]
    public static int __stdio_common_vsscanf(ulong opts, uint s, uint n, uint fmt, uint loc, uint va) => CFormat.Scanf(M, StringInput(s, false, n == 0xFFFFFFFF ? int.MaxValue : (int)n), FmtStr(fmt, false), new VaList(M, va), false);

    [Export]
    public static int __stdio_common_vswprintf(ulong opts, uint buf, uint n, uint fmt, uint loc, uint va)
    {
        string s = Fmt(fmt, new VaList(M, va), true);
        if (buf == 0)
        {
            return s.Length;
        }

        int r = SWPrintf(buf, n, s, true);
        return (opts & 2) != 0 || s.Length < n ? r : -1;
    }

    [Export]
    public static int __stdio_common_vswprintf_s(ulong opts, uint buf, uint n, uint fmt, uint loc, uint va) => SWPrintf(buf, n, Fmt(fmt, new VaList(M, va), true), true);

    [Export]
    public static int __stdio_common_vswscanf(ulong opts, uint s, uint n, uint fmt, uint loc, uint va) => CFormat.Scanf(M, StringInput(s, true, n == 0xFFFFFFFF ? int.MaxValue : (int)n), FmtStr(fmt, true), new VaList(M, va), true);
}
