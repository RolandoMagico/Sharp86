using System.Text;
using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;

namespace Sharp86.Api;

/// <summary>Common helpers for all API implementations.</summary>
public static class W
{
    public static Emulator E = null!;

    public static Memory M => E.Mem;
    public static X86Cpu CPU => E.Cpu;

    public const uint TRUE = 1;
    public const uint FALSE = 0;
    public const uint INVALID_HANDLE_VALUE = 0xFFFFFFFF;
    public const uint ERROR_SUCCESS = 0;
    public const uint ERROR_FILE_NOT_FOUND = 2;
    public const uint ERROR_PATH_NOT_FOUND = 3;
    public const uint ERROR_ACCESS_DENIED = 5;
    public const uint ERROR_INVALID_HANDLE = 6;
    public const uint ERROR_NOT_ENOUGH_MEMORY = 8;
    public const uint ERROR_NO_MORE_FILES = 18;
    public const uint ERROR_SHARING_VIOLATION = 32;
    public const uint ERROR_HANDLE_EOF = 38;
    public const uint ERROR_NOT_SUPPORTED = 50;
    public const uint ERROR_FILE_EXISTS = 80;
    public const uint ERROR_INVALID_PARAMETER = 87;
    public const uint ERROR_CALL_NOT_IMPLEMENTED = 120;
    public const uint ERROR_INSUFFICIENT_BUFFER = 122;
    public const uint ERROR_MOD_NOT_FOUND = 126;
    public const uint ERROR_PROC_NOT_FOUND = 127;
    public const uint ERROR_DIR_NOT_EMPTY = 145;
    public const uint ERROR_ALREADY_EXISTS = 183;
    public const uint ERROR_ENVVAR_NOT_FOUND = 203;
    public const uint ERROR_MORE_DATA = 234;
    public const uint ERROR_NO_MORE_ITEMS = 259;

    public static uint Fail(uint error)
    {
        E.LastError = error;
        return 0;
    }

    public static bool FailB(uint error)
    {
        E.LastError = error;
        return false;
    }

    /// <summary>Reads an ANSI string (code page 1252) from guest memory.</summary>
    public static string A(uint p) => E.ReadAnsiString(p);

    public static string U(uint p) => p == 0 ? string.Empty : M.ReadUtf16(p);

    /// <summary>
    /// Copies s to buf (size in characters). Return value as for most Win32 functions:
    /// length without NUL on success, otherwise the required size including NUL.
    /// </summary>
    public static uint OutA(string s, uint buf, uint size)
    {
        var b = Emulator.Ansi.GetBytes(s);
        if (buf == 0 || size < b.Length + 1)
        {
            return (uint)b.Length + 1;
        }

        M.Write(buf, b);
        M.Write8(buf + (uint)b.Length, 0);
        return (uint)b.Length;
    }

    public static uint OutW(string s, uint buf, uint size)
    {
        if (buf == 0 || size < s.Length + 1)
        {
            return (uint)s.Length + 1;
        }

        M.WriteUtf16(buf, s);
        return (uint)s.Length;
    }

    /// <summary>Copies with truncation (GetModuleFileName semantics).</summary>
    public static uint OutTruncA(string s, uint buf, uint size)
    {
        if (size == 0)
        {
            return 0;
        }

        var b = Emulator.Ansi.GetBytes(s);
        int n = Math.Min(b.Length, (int)size - 1);
        M.Write(buf, b.AsSpan(0, n));
        M.Write8(buf + (uint)n, 0);
        if (n < b.Length)
        {
            E.LastError = ERROR_INSUFFICIENT_BUFFER;
            return size;
        }

        return (uint)n;
    }

    public static uint OutTruncW(string s, uint buf, uint size)
    {
        if (size == 0)
        {
            return 0;
        }

        int n = Math.Min(s.Length, (int)size - 1);
        M.WriteUtf16(buf, s[..n]);
        if (n < s.Length)
        {
            E.LastError = ERROR_INSUFFICIENT_BUFFER;
            return size;
        }

        return (uint)n;
    }

    public static uint ErrorFromException(Exception ex) => ex switch
    {
        FileNotFoundException => ERROR_FILE_NOT_FOUND,
        DirectoryNotFoundException => ERROR_PATH_NOT_FOUND,
        UnauthorizedAccessException => ERROR_ACCESS_DENIED,
        PathTooLongException => 206,
        IOException io when (io.HResult & 0xFFFF) == 32 => ERROR_SHARING_VIOLATION,
        IOException io when io.Message.Contains("exists", StringComparison.OrdinalIgnoreCase) => ERROR_FILE_EXISTS,
        IOException => ERROR_ACCESS_DENIED,
        _ => ERROR_INVALID_PARAMETER,
    };

    // ---- Time
    public static readonly DateTime FileTimeEpoch = new(1601, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static ulong ToFileTime(DateTime utc) => (ulong)(utc.ToUniversalTime() - FileTimeEpoch).Ticks;

    public static DateTime FromFileTime(ulong ft) => FileTimeEpoch.AddTicks((long)Math.Min(ft, (ulong)DateTime.MaxValue.Ticks - (ulong)FileTimeEpoch.Ticks));

    public static void WriteSystemTime(uint p, DateTime t)
    {
        M.Write16(p, (ushort)t.Year);
        M.Write16(p + 2, (ushort)t.Month);
        M.Write16(p + 4, (ushort)t.DayOfWeek);
        M.Write16(p + 6, (ushort)t.Day);
        M.Write16(p + 8, (ushort)t.Hour);
        M.Write16(p + 10, (ushort)t.Minute);
        M.Write16(p + 12, (ushort)t.Second);
        M.Write16(p + 14, (ushort)t.Millisecond);
    }

    public static DateTime ReadSystemTime(uint p, DateTimeKind kind) =>
        new(M.Read16(p), Math.Max((int)M.Read16(p + 2), 1), Math.Max((int)M.Read16(p + 6), 1), M.Read16(p + 8), M.Read16(p + 10), M.Read16(p + 12), M.Read16(p + 14), kind);

    public static string Utf16OrAnsi(uint p, bool wide) => wide ? U(p) : A(p);

    public static Encoding Latin1 => Encoding.Latin1;
}
