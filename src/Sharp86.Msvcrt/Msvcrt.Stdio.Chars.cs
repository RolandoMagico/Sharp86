using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: character and line I/O of streams.</content>
public static partial class Msvcrt
{
    public static int ReadByteRaw(CrtFd fd)
    {
        if (fd.Console != null)
        {
            Span<byte> b = stackalloc byte[1];
            return E.Console.Read(b, crlf: false) == 1 ? b[0] : EOF;
        }

        if (fd.Stream == null)
        {
            return EOF;
        }

        int c = fd.Stream.ReadByte();
        if (fd.Text && c == '\r' && fd.Stream.CanSeek)
        {
            int n = fd.Stream.ReadByte();
            if (n == '\n')
            {
                return '\n';
            }

            if (n >= 0)
            {
                fd.Stream.Seek(-1, SeekOrigin.Current);
            }
        }

        return c;
    }

    public static int FileGetc(uint f)
    {
        var fd = FdOf(f);
        if (fd == null)
        {
            return EOF;
        }

        if (Files.TryGetValue(f, out var e) && e.Unget >= 0)
        {
            Files[f] = (e.Fd, -1);
            return e.Unget;
        }

        int c = ReadByteRaw(fd);
        if (c < 0)
        {
            SetFlag(f, IOEOF, true);
        }

        return c;
    }

    public static int WriteString(uint f, string s, bool wide)
    {
        var fd = FdOf(f);
        if (fd == null)
        {
            return -1;
        }

        if (wide && fd.Console is ConsoleKind k)
        {
            E.Console.WriteText(k == ConsoleKind.Err, s);
            return s.Length;
        }

        var bytes = wide ? Emulator.Ansi.GetBytes(s) : Latin1.GetBytes(s);
        if (!FdWrite(fd, bytes))
        {
            SetFlag(f, IOERR, true);
            return -1;
        }

        return wide ? s.Length : bytes.Length;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static int fgetc(uint f) => FileGetc(f);

    [Export]
    public static uint fgets(uint buf, int n, uint f)
    {
        if (n <= 0)
        {
            return 0;
        }

        int i = 0;
        while (i < n - 1)
        {
            int c = FileGetc(f);
            if (c < 0)
            {
                break;
            }

            M.Write8(buf + (uint)i++, (byte)c);
            if (c == '\n')
            {
                break;
            }
        }

        if (i == 0)
        {
            return 0;
        }

        M.Write8(buf + (uint)i, 0);
        return buf;
    }

    [Export]
    public static uint fgetwc(uint f)
    {
        int c = FileGetc(f);
        if (c < 0)
        {
            return 0xFFFF;
        }

        if (c < 0x80)
        {
            return (uint)c;
        }

        return Emulator.Ansi.GetString([(byte)c])[0];
    }

    [Export]
    public static uint fgetws(uint buf, int n, uint f)
    {
        int i = 0;
        while (i < n - 1)
        {
            uint c = fgetwc(f);
            if (c == 0xFFFF)
            {
                break;
            }

            M.Write16(buf + ((uint)i++ * 2), (ushort)c);
            if (c == '\n')
            {
                break;
            }
        }

        if (i == 0)
        {
            return 0;
        }

        M.Write16(buf + ((uint)i * 2), 0);
        return buf;
    }

    [Export]
    public static int fputc(int c, uint f) => FileWrite(f, [(byte)c]) ? c & 0xFF : EOF;

    [Export]
    public static int fputs(uint s, uint f) => FileWrite(f, M.ReadBytes(s, M.StrLen(s))) ? 0 : EOF;

    [Export]
    public static uint fputwc(uint c, uint f) => WriteString(f, ((char)c).ToString(), true) >= 0 ? c & 0xFFFF : 0xFFFF;

    [Export]
    public static int fputws(uint s, uint f) => WriteString(f, U(s), true) >= 0 ? 0 : -1;

    [Export]
    public static int getc(uint f) => FileGetc(f);

    [Export]
    public static int getchar() => FileGetc(Iob);

    [Export]
    public static uint gets(uint buf)
    {
        int i = 0, c;
        while ((c = FileGetc(Iob)) >= 0 && c != '\n')
        {
            M.Write8(buf + (uint)i++, (byte)c);
        }

        if (c < 0 && i == 0)
        {
            return 0;
        }

        M.Write8(buf + (uint)i, 0);
        return buf;
    }

    [Export]
    public static uint gets_s(uint buf, uint size)
    {
        int i = 0, c;
        while ((c = FileGetc(Iob)) >= 0 && c != '\n')
        {
            if (i < size - 1)
            {
                M.Write8(buf + (uint)i++, (byte)c);
            }
        }

        if (c < 0 && i == 0)
        {
            return 0;
        }

        M.Write8(buf + (uint)i, 0);
        return buf;
    }

    [Export]
    public static uint getwc(uint f) => fgetwc(f);

    [Export]
    public static uint getwchar() => fgetwc(Iob);

    [Export]
    public static int putc(int c, uint f) => fputc(c, f);

    [Export]
    public static int putchar(int c) => fputc(c, StdoutFile);

    [Export]
    public static int puts(uint s)
    {
        var b = M.ReadBytes(s, M.StrLen(s));
        return FileWrite(StdoutFile, b) && FileWrite(StdoutFile, "\n"u8) ? 0 : EOF;
    }

    [Export]
    public static uint putwc(uint c, uint f) => fputwc(c, f);

    [Export]
    public static uint putwchar(uint c) => fputwc(c, StdoutFile);

    [Export]
    public static int ungetc(int c, uint f)
    {
        if (c == EOF || !Files.TryGetValue(f, out var e))
        {
            return EOF;
        }

        Files[f] = (e.Fd, c & 0xFF);
        SetFlag(f, IOEOF, false);
        return c & 0xFF;
    }

    [Export]
    public static int _fgetchar() => FileGetc(Iob);

    [Export]
    public static int _fgetc_nolock(uint f) => FileGetc(f);

    [Export]
    public static int _filbuf(uint f) => FileGetc(f);

    [Export]
    public static int _flsbuf(int c, uint f) => fputc(c, f);

    [Export]
    public static int _fputchar(int c) => fputc(c, StdoutFile);

    [Export]
    public static int _fputc_nolock(int c, uint f) => fputc(c, f);

    [Export]
    public static int _getc_nolock(uint f) => FileGetc(f);

    [Export]
    public static int _putc_nolock(int c, uint f) => fputc(c, f);

    [Export]
    public static int _putws(uint s) => WriteString(StdoutFile, U(s) + "\n", true) >= 0 ? 0 : -1;
}
