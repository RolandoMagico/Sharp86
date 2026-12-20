using System.Text;
using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;

namespace Sharp86.Api;

/// <summary>Common helpers for all API implementations.</summary>
public static class W
{
    /// <summary>Win32 BOOL value for "true".</summary>
    public const uint TRUE = 1;

    /// <summary>Win32 BOOL value for "false".</summary>
    public const uint FALSE = 0;

    /// <summary>Handle value returned by CreateFile and similar functions on failure.</summary>
    public const uint INVALID_HANDLE_VALUE = 0xFFFFFFFF;

    /// <summary>The operation succeeded.</summary>
    public const uint ERROR_SUCCESS = 0;

    /// <summary>The file was not found.</summary>
    public const uint ERROR_FILE_NOT_FOUND = 2;

    /// <summary>The directory was not found.</summary>
    public const uint ERROR_PATH_NOT_FOUND = 3;

    /// <summary>Access was denied.</summary>
    public const uint ERROR_ACCESS_DENIED = 5;

    /// <summary>The handle is invalid.</summary>
    public const uint ERROR_INVALID_HANDLE = 6;

    /// <summary>Not enough memory is available.</summary>
    public const uint ERROR_NOT_ENOUGH_MEMORY = 8;

    /// <summary>There are no more files (end of a FindNextFile search).</summary>
    public const uint ERROR_NO_MORE_FILES = 18;

    /// <summary>The file is in use by another process.</summary>
    public const uint ERROR_SHARING_VIOLATION = 32;

    /// <summary>The end of the file was reached.</summary>
    public const uint ERROR_HANDLE_EOF = 38;

    /// <summary>The request is not supported.</summary>
    public const uint ERROR_NOT_SUPPORTED = 50;

    /// <summary>The file already exists.</summary>
    public const uint ERROR_FILE_EXISTS = 80;

    /// <summary>A parameter is invalid.</summary>
    public const uint ERROR_INVALID_PARAMETER = 87;

    /// <summary>The function is not implemented.</summary>
    public const uint ERROR_CALL_NOT_IMPLEMENTED = 120;

    /// <summary>The caller's buffer is too small.</summary>
    public const uint ERROR_INSUFFICIENT_BUFFER = 122;

    /// <summary>The module (DLL) was not found.</summary>
    public const uint ERROR_MOD_NOT_FOUND = 126;

    /// <summary>The exported function was not found.</summary>
    public const uint ERROR_PROC_NOT_FOUND = 127;

    /// <summary>The file position would be before the start of the file.</summary>
    public const uint ERROR_NEGATIVE_SEEK = 131;

    /// <summary>The directory is not empty.</summary>
    public const uint ERROR_DIR_NOT_EMPTY = 145;

    /// <summary>The object or file already exists.</summary>
    public const uint ERROR_ALREADY_EXISTS = 183;

    /// <summary>The environment variable does not exist.</summary>
    public const uint ERROR_ENVVAR_NOT_FOUND = 203;

    /// <summary>More data is available than fits into the buffer.</summary>
    public const uint ERROR_MORE_DATA = 234;

    /// <summary>There are no more items (end of an enumeration).</summary>
    public const uint ERROR_NO_MORE_ITEMS = 259;

    /// <summary>Start of the FILETIME time scale: January 1, 1601 (UTC).</summary>
    public static readonly DateTime FileTimeEpoch = new(1601, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>The running emulator; set by its constructor.</summary>
    public static Emulator E = null!;

    /// <summary>Gets the guest memory.</summary>
    public static Memory M => E.Mem;

    /// <summary>Gets the emulated CPU.</summary>
    public static X86Cpu CPU => E.Cpu;

    /// <summary>Gets the Latin-1 encoding, which maps bytes 0..255 to the same character codes.</summary>
    public static Encoding Latin1 => Encoding.Latin1;

    /// <summary>Sets the last error, for API functions that report failure with 0 or NULL.</summary>
    /// <param name="error">Win32 error code.</param>
    /// <returns>Always 0.</returns>
    public static uint Fail(uint error)
    {
        E.LastError = error;
        return 0;
    }

    /// <summary>Sets the last error, for API functions that return a BOOL.</summary>
    /// <param name="error">Win32 error code.</param>
    /// <returns>Always false.</returns>
    public static bool FailB(uint error)
    {
        E.LastError = error;
        return false;
    }

    /// <summary>Reads an ANSI string (code page 1252) from guest memory.</summary>
    /// <param name="p">Guest address of the string.</param>
    /// <returns>The string; empty for a null pointer.</returns>
    public static string A(uint p) => E.ReadAnsiString(p);

    /// <summary>Reads a UTF-16 string from guest memory.</summary>
    /// <param name="p">Guest address of the string.</param>
    /// <returns>The string; empty for a null pointer.</returns>
    public static string U(uint p) => p == 0 ? string.Empty : M.ReadUtf16(p);

    /// <summary>Copies s to buf (size in characters).</summary>
    /// <param name="s">String to copy.</param>
    /// <param name="buf">Guest address of the buffer.</param>
    /// <param name="size">Size of the buffer in characters.</param>
    /// <returns>As for most Win32 functions: length without NUL on success, otherwise the required size including NUL.</returns>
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

    /// <summary>UTF-16 version of <see cref="OutA"/>; the size is in characters.</summary>
    /// <param name="s">String to copy.</param>
    /// <param name="buf">Guest address of the buffer.</param>
    /// <param name="size">Size of the buffer in characters.</param>
    /// <returns>Length without NUL on success, otherwise the required size including NUL.</returns>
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
    /// <param name="s">String to copy.</param>
    /// <param name="buf">Guest address of the buffer.</param>
    /// <param name="size">Size of the buffer in characters.</param>
    /// <returns>Number of characters without NUL; the size of the buffer if the string was truncated.</returns>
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

    /// <summary>UTF-16 version of <see cref="OutTruncA"/>; the size is in characters.</summary>
    /// <param name="s">String to copy.</param>
    /// <param name="buf">Guest address of the buffer.</param>
    /// <param name="size">Size of the buffer in characters.</param>
    /// <returns>Number of characters without NUL; the size of the buffer if the string was truncated.</returns>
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

    /// <summary><see cref="OutW"/> or <see cref="OutA"/>, for code shared by the W and A versions of a function.</summary>
    /// <param name="s">String to copy.</param>
    /// <param name="buf">Guest address of the buffer.</param>
    /// <param name="size">Size of the buffer in characters.</param>
    /// <param name="wide">Write UTF-16 instead of ANSI.</param>
    /// <returns>Length without NUL on success, otherwise the required size including NUL.</returns>
    public static uint Out(string s, uint buf, uint size, bool wide) => wide ? OutW(s, buf, size) : OutA(s, buf, size);

    /// <summary><see cref="OutTruncW"/> or <see cref="OutTruncA"/>, for code shared by the W and A versions of a function.</summary>
    /// <param name="s">String to copy.</param>
    /// <param name="buf">Guest address of the buffer.</param>
    /// <param name="size">Size of the buffer in characters.</param>
    /// <param name="wide">Write UTF-16 instead of ANSI.</param>
    /// <returns>Number of characters without NUL; the size of the buffer if the string was truncated.</returns>
    public static uint OutTrunc(string s, uint buf, uint size, bool wide) => wide ? OutTruncW(s, buf, size) : OutTruncA(s, buf, size);

    /// <summary>Writes a string with a NUL at the end as UTF-16 (<paramref name="wide"/>) or ANSI.</summary>
    /// <param name="p">Guest address that receives the string.</param>
    /// <param name="s">String to write.</param>
    /// <param name="wide">Write UTF-16 instead of ANSI.</param>
    public static void WriteString(uint p, string s, bool wide)
    {
        if (wide)
        {
            M.WriteUtf16(p, s);
        }
        else
        {
            E.WriteAnsiString(p, s);
        }
    }

    /// <summary>Size of a character in the W or A version of a function.</summary>
    /// <param name="wide">UTF-16 instead of ANSI.</param>
    /// <returns>2 for UTF-16, 1 for ANSI.</returns>
    public static uint CharSize(bool wide) => wide ? 2u : 1u;

    /// <summary>Translates a .NET exception (mostly from file access) into a Win32 error code.</summary>
    /// <param name="ex">The exception.</param>
    /// <returns>The error code (ERROR_*).</returns>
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

    /// <summary>Converts a time to a FILETIME value.</summary>
    /// <param name="utc">The time; a local time is converted to UTC.</param>
    /// <returns>Number of 100 ns units since 1601 (UTC).</returns>
    public static ulong ToFileTime(DateTime utc) => (ulong)(utc.ToUniversalTime() - FileTimeEpoch).Ticks;

    /// <summary>Converts a FILETIME value to a UTC time; values beyond the .NET range are limited to the maximum.</summary>
    /// <param name="ft">Number of 100 ns units since 1601 (UTC).</param>
    /// <returns>The time in UTC.</returns>
    public static DateTime FromFileTime(ulong ft) => FileTimeEpoch.AddTicks((long)Math.Min(ft, (ulong)DateTime.MaxValue.Ticks - (ulong)FileTimeEpoch.Ticks));

    /// <summary>Writes a SYSTEMTIME structure (eight 16-bit fields) to guest memory.</summary>
    /// <param name="p">Guest address of the structure.</param>
    /// <param name="t">The time.</param>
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

    /// <summary>Reads a SYSTEMTIME structure from guest memory; a month or day of 0 is read as 1.</summary>
    /// <param name="p">Guest address of the structure.</param>
    /// <param name="kind">Kind of the returned time (UTC or local); the fields are not converted.</param>
    /// <returns>The time.</returns>
    public static DateTime ReadSystemTime(uint p, DateTimeKind kind) =>
        new(M.Read16(p), Math.Max((int)M.Read16(p + 2), 1), Math.Max((int)M.Read16(p + 6), 1), M.Read16(p + 8), M.Read16(p + 10), M.Read16(p + 12), M.Read16(p + 14), kind);

    /// <summary>Reads a string as UTF-16 (<paramref name="wide"/>) or ANSI, for code shared by the W and A versions of a function.</summary>
    /// <param name="p">Guest address of the string.</param>
    /// <param name="wide">The string is UTF-16 instead of ANSI.</param>
    /// <returns>The string; empty for a null pointer.</returns>
    public static string Utf16OrAnsi(uint p, bool wide) => wide ? U(p) : A(p);
}
