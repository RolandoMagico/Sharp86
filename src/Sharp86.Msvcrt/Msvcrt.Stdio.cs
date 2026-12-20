using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: streams (FILE).</content>
public static partial class Msvcrt
{
    public const int EOF = -1;
    public const uint IOREAD = 1;
    public const uint IOWRT = 2;
    public const uint IOEOF = 0x10;
    public const uint IOERR = 0x20;
    public const uint IORW = 0x80;
    public const int FileSize = 32;

    public static readonly Dictionary<uint, (int Fd, int Unget)> Files = new();
    public static uint IobBase;

    public static uint Iob
    {
        get
        {
            EnsureInit();
            return IobBase;
        }
    }

    public static uint StdoutFile => Iob + FileSize;

    public static void InitStdio()
    {
        IobBase = E.ProcessHeap.Alloc(FileSize * 20, true);
        Fds[0] = new CrtFd
        {
            Console = ConsoleKind.In,
        };
        Fds[1] = new CrtFd
        {
            Console = ConsoleKind.Out,
        };
        Fds[2] = new CrtFd
        {
            Console = ConsoleKind.Err,
        };
        for (int i = 0; i < 3; i++)
        {
            uint f = IobBase + (uint)(i * FileSize);
            M.Write32(f + 12, i == 0 ? IOREAD : IOWRT);
            M.Write32(f + 16, (uint)i);
            Files[f] = (i, -1);
        }

        E.State["crt.flushall"] = (Action)(() =>
        {
            E.Console.Flush();
            foreach (var fd in Fds.Values)
            {
                try
                {
                    fd.Stream?.Flush();
                }
                catch
                {
                }
            }
        });
    }

    public static uint NewFile(int fd, uint flags)
    {
        uint f = E.ProcessHeap.Alloc(FileSize, true);
        M.Write32(f + 12, flags);
        M.Write32(f + 16, (uint)fd);
        Files[f] = (fd, -1);
        return f;
    }

    public static CrtFd? FdOf(uint file)
    {
        EnsureInit();
        if (file == 0)
        {
            return null;
        }

        if (Files.TryGetValue(file, out var e))
        {
            return Fds.GetValueOrDefault(e.Fd);
        }

        // unknown FILE*: read the descriptor from the struct
        return M.IsMapped(file + 16) ? Fds.GetValueOrDefault((int)M.Read32(file + 16)) : null;
    }

    public static void SetFlag(uint f, uint bit, bool on)
    {
        uint fl = M.Read32(f + 12);
        M.Write32(f + 12, on ? fl | bit : fl & ~bit);
    }

    public static bool FileWrite(uint f, ReadOnlySpan<byte> data)
    {
        var fd = FdOf(f);
        if (fd == null)
        {
            return false;
        }

        return FdWrite(fd, data);
    }

    public static uint OpenFile(string winPath, string mode)
    {
        EnsureInit();
        var fd = OpenFd(winPath, mode);
        if (fd == null)
        {
            return 0;
        }

        bool read = mode.Contains('r') || mode.Contains('+'), write = !mode.StartsWith('r') || mode.Contains('+');
        return NewFile(NewFd(fd), (read ? IOREAD : 0) | (write ? IOWRT : 0) | (mode.Contains('+') ? IORW : 0));
    }

    public static int SeekCore(uint f, long off, int origin)
    {
        var fd = FdOf(f);
        if (fd?.Stream == null || !fd.Stream.CanSeek)
        {
            return -1;
        }

        fd.Stream.Flush();
        try
        {
            fd.Stream.Seek(off, (SeekOrigin)origin);
        }
        catch (IOException)
        {
            SetErrno(22); // EINVAL: before the start of the file
            return -1;
        }

        if (Files.TryGetValue(f, out var e))
        {
            Files[f] = (e.Fd, -1);
        }

        SetFlag(f, IOEOF, false);
        return 0;
    }

    public static long TellCore(uint f)
    {
        var fd = FdOf(f);
        if (fd?.Stream == null || !fd.Stream.CanSeek)
        {
            return -1;
        }

        long p = fd.Stream.Position;
        if (Files.TryGetValue(f, out var e) && e.Unget >= 0)
        {
            p--;
        }

        return p;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static void clearerr(uint f) => SetFlag(f, IOEOF | IOERR, false);

    [Export]
    public static int fclose(uint f)
    {
        if (!Files.TryGetValue(f, out var e))
        {
            return EOF;
        }

        if (e.Fd > 2)
        {
            Fds.GetValueOrDefault(e.Fd)?.Stream?.Dispose();
            Fds.Remove(e.Fd);
            Files.Remove(f);
            E.ProcessHeap.Free(f);
        }
        else
        {
            E.Console.Flush();
        }

        return 0;
    }

    [Export]
    public static int feof(uint f) => (M.Read32(f + 12) & IOEOF) != 0 ? 1 : 0;

    [Export]
    public static int ferror(uint f) => (M.Read32(f + 12) & IOERR) != 0 ? 1 : 0;

    [Export]
    public static int fflush(uint f)
    {
        if (f == 0)
        {
            E.Console.Flush();
            foreach (var fd in Fds.Values)
            {
                fd.Stream?.Flush();
            }

            return 0;
        }

        var d = FdOf(f);
        if (d?.Console != null)
        {
            E.Console.Flush();
        }
        else
        {
            d?.Stream?.Flush();
        }

        return 0;
    }

    [Export]
    public static int fgetpos(uint f, uint pos)
    {
        M.Write64(pos, (ulong)TellCore(f));
        return 0;
    }

    [Export]
    public static uint fopen(uint name, uint mode) => OpenFile(A(name), M.ReadAnsi(mode));

    [Export]
    public static int fopen_s(uint pf, uint name, uint mode)
    {
        uint f = fopen(name, mode);
        M.Write32(pf, f);
        return f == 0 ? GetErrno() : 0;
    }

    [Export]
    public static uint fread(uint buf, uint size, uint count, uint f)
    {
        uint total = size * count;
        if (total == 0)
        {
            return 0;
        }

        var fd = FdOf(f);
        if (fd == null)
        {
            return 0;
        }

        uint n = 0;
        if (Files.TryGetValue(f, out var e) && e.Unget >= 0)
        {
            M.Write8(buf, (byte)e.Unget);
            Files[f] = (e.Fd, -1);
            n = 1;
        }

        if (fd.Stream != null && !fd.Text)
        {
            var tmp = new byte[total - n];
            int got = 0, r;
            while (got < tmp.Length && (r = fd.Stream.Read(tmp, got, tmp.Length - got)) > 0)
            {
                got += r;
            }

            M.Write(buf + n, tmp.AsSpan(0, got));
            n += (uint)got;
            if (n < total)
            {
                SetFlag(f, IOEOF, true);
            }
        }
        else
        {
            while (n < total)
            {
                int c = ReadByteRaw(fd);
                if (c < 0)
                {
                    SetFlag(f, IOEOF, true);
                    break;
                }

                M.Write8(buf + n++, (byte)c);
            }
        }

        return n / size;
    }

    [Export]
    public static uint freopen(uint name, uint mode, uint f)
    {
        var fd = OpenFd(A(name), M.ReadAnsi(mode));
        if (fd == null)
        {
            return 0;
        }

        if (Files.TryGetValue(f, out var e))
        {
            Fds.GetValueOrDefault(e.Fd)?.Stream?.Dispose();
            Fds[e.Fd] = fd;
            Files[f] = (e.Fd, -1);
        }

        M.Write32(f + 12, M.ReadAnsi(mode).StartsWith('r') ? IOREAD : IOWRT);
        return f;
    }

    [Export]
    public static int fseek(uint f, int off, int origin) => SeekCore(f, off, origin);

    [Export]
    public static int fsetpos(uint f, uint pos) => SeekCore(f, (long)M.Read64(pos), 0);

    [Export]
    public static int ftell(uint f) => (int)TellCore(f);

    [Export]
    public static uint fwrite(uint buf, uint size, uint count, uint f)
    {
        uint total = size * count;
        if (total == 0)
        {
            return 0;
        }

        if (!FileWrite(f, M.ReadBytes(buf, (int)total)))
        {
            SetFlag(f, IOERR, true);
            return 0;
        }

        return count;
    }

    [Export]
    public static void rewind(uint f)
    {
        SeekCore(f, 0, 0);
        clearerr(f);
    }

    [Export]
    public static void setbuf(uint f, uint buf)
    {
    }

    [Export]
    public static int setvbuf(uint f, uint buf, int mode, uint size) => 0;

    [Export]
    public static uint tmpfile()
    {
        string path = Path.GetTempFileName();
        var fd = new CrtFd
        {
            Stream = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None, 4096, FileOptions.DeleteOnClose),
            Text = false,
        };
        return NewFile(NewFd(fd), IOREAD | IOWRT | IORW);
    }

    [Export]
    public static uint tmpnam(uint buf)
    {
        string n = @"C:\windows\temp\t" + Random.Shared.Next(0x10000, 0xFFFFF).ToString("x") + ".tmp";
        if (buf == 0)
        {
            buf = StaticBuf("tmpnam", 260);
        }

        E.WriteAnsiString(buf, n);
        return buf;
    }

    [Export]
    public static int _fcloseall()
    {
        int n = 0;
        foreach (var f in Files.Keys.ToList())
        {
            if (Files[f].Fd > 2)
            {
                fclose(f);
                n++;
            }
        }

        return n;
    }

    [Export]
    public static uint _fdopen(int fd, uint mode)
    {
        EnsureInit();
        if (!Fds.ContainsKey(fd))
        {
            return 0;
        }

        string m = M.ReadAnsi(mode);
        return NewFile(fd, m.StartsWith('r') && !m.Contains('+') ? IOREAD : IOWRT | IOREAD);
    }

    [Export]
    public static int _fileno(uint f) => Files.TryGetValue(f, out var e) ? e.Fd : (int)M.Read32(f + 16);

    [Export]
    public static int _flushall() => fflush(0);

    [Export]
    public static int _fseeki64(uint f, long off, int origin) => SeekCore(f, off, origin);

    [Export]
    public static int _fseek_nolock(uint f, int off, int origin) => SeekCore(f, off, origin);

    [Export]
    public static uint _fsopen(uint name, uint mode, int share) => OpenFile(A(name), M.ReadAnsi(mode));

    [Export]
    public static long _ftelli64(uint f) => TellCore(f);

    [Export]
    public static int _ftell_nolock(uint f) => (int)TellCore(f);

    [Export]
    [DataExport]
    public static uint _iob(ApiCall c) => Iob;

    [Export]
    public static void _lock(int n)
    {
    }

    [Export]
    public static void _lock_file(uint f)
    {
    }

    [Export]
    public static void _unlock(int n)
    {
    }

    [Export]
    public static void _unlock_file(uint f)
    {
    }

    [Export]
    public static uint _wfopen(uint name, uint mode) => OpenFile(U(name), U(mode));

    [Export]
    public static int _wfopen_s(uint pf, uint name, uint mode)
    {
        uint f = _wfopen(name, mode);
        M.Write32(pf, f);
        return f == 0 ? GetErrno() : 0;
    }

    [Export]
    public static uint _wfsopen(uint name, uint mode, int share) => OpenFile(U(name), U(mode));

    [Export]
    public static uint __acrt_iob_func(uint i) => Iob + (i * FileSize);

    [Export]
    public static uint __iob_func() => Iob;
}
