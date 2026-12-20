using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: low-level I/O on file descriptors.</content>
public static partial class Msvcrt
{
    public static readonly Dictionary<int, CrtFd> Fds = new();

    public static int NewFd(CrtFd fd)
    {
        int n = 3;
        while (Fds.ContainsKey(n))
        {
            n++;
        }

        Fds[n] = fd;
        return n;
    }

    public static bool FdWrite(CrtFd fd, ReadOnlySpan<byte> data)
    {
        if (fd.Console is ConsoleKind k)
        {
            E.Console.Write(k == ConsoleKind.Err, data);
            return true;
        }

        if (fd.Stream == null || !fd.Stream.CanWrite)
        {
            return false;
        }

        if (fd.Append)
        {
            fd.Stream.Seek(0, SeekOrigin.End);
        }

        fd.Stream.Write(data);
        return true;
    }

    public static CrtFd? OpenFd(string winPath, string mode)
    {
        string host = E.Paths.ToHost(winPath);
        if (host == "NUL")
        {
            return new CrtFd
            {
                Stream = Stream.Null,
            };
        }

        if (host is "CON" or "CONOUT$")
        {
            return new CrtFd
            {
                Console = mode.StartsWith('r') ? ConsoleKind.In : ConsoleKind.Out,
            };
        }

        bool plus = mode.Contains('+');
        try
        {
            FileStream fs = mode[0] switch
            {
                'r' => new FileStream(host, FileMode.Open, plus ? FileAccess.ReadWrite : FileAccess.Read, FileShare.ReadWrite | FileShare.Delete),
                'w' => new FileStream(host, mode.Contains('x') ? FileMode.CreateNew : FileMode.Create, plus ? FileAccess.ReadWrite : FileAccess.Write, FileShare.ReadWrite | FileShare.Delete),
                'a' => new FileStream(host, FileMode.OpenOrCreate, plus ? FileAccess.ReadWrite : FileAccess.Write, FileShare.ReadWrite | FileShare.Delete),
                _ => throw new ArgumentException(),
            };
            if (mode[0] == 'a')
            {
                fs.Seek(0, SeekOrigin.End);
            }

            return new CrtFd
            {
                Stream = fs,
                HostPath = host,
                Text = !mode.Contains('b'),
                Append = mode[0] == 'a',
            };
        }
        catch (Exception ex)
        {
            SetErrno(ex is FileNotFoundException or DirectoryNotFoundException ? 2 : ex is UnauthorizedAccessException ? 13 : ex is IOException && File.Exists(host) ? 17 : 22);
            if (E.Options.Trace)
            {
                E.Log($"[crt] fopen(\"{winPath}\" -> \"{host}\", \"{mode}\"): {ex.Message}");
            }

            return null;
        }
    }

    public static int OpenLow(string winPath, int flags)
    {
        EnsureInit();
        string host = E.Paths.ToHost(winPath);
        int acc = flags & 3;
        bool create = (flags & 0x100) != 0, trunc = (flags & 0x200) != 0, excl = (flags & 0x400) != 0, append = (flags & 8) != 0;
        FileMode mode = create ? (excl ? FileMode.CreateNew : trunc ? FileMode.Create : FileMode.OpenOrCreate) : trunc ? FileMode.Truncate : FileMode.Open;
        FileAccess fa = acc == 0 ? FileAccess.Read : acc == 1 ? FileAccess.Write : FileAccess.ReadWrite;
        if (fa == FileAccess.Read && mode != FileMode.Open)
        {
            fa = FileAccess.ReadWrite;
        }

        try
        {
            var fs = new FileStream(host, mode, fa, FileShare.ReadWrite | FileShare.Delete);
            return NewFd(new CrtFd { Stream = fs, HostPath = host, Text = (flags & 0x8000) == 0 && (flags & 0x4000) != 0, Append = append });
        }
        catch (Exception ex)
        {
            SetErrno(ex is FileNotFoundException or DirectoryNotFoundException ? 2 : ex is UnauthorizedAccessException ? 13 : 17);
            return -1;
        }
    }

    public static long LSeek(int fd, long off, int origin)
    {
        EnsureInit();
        if (!Fds.TryGetValue(fd, out var d) || d.Stream == null || !d.Stream.CanSeek)
        {
            SetErrno(9);
            return -1;
        }

        try
        {
            return d.Stream.Seek(off, (SeekOrigin)origin);
        }
        catch (IOException)
        {
            SetErrno(22); // EINVAL: before the start of the file
            return -1;
        }
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static int _chsize(int fd, int size)
    {
        Fds.GetValueOrDefault(fd)?.Stream?.SetLength(size);
        return 0;
    }

    [Export]
    public static int _chsize_s(int fd, long size)
    {
        Fds.GetValueOrDefault(fd)?.Stream?.SetLength(size);
        return 0;
    }

    [Export]
    public static int _close(int fd)
    {
        if (fd <= 2)
        {
            return 0;
        }

        if (!Fds.Remove(fd, out var d))
        {
            SetErrno(9);
            return -1;
        }

        d.Stream?.Dispose();
        return 0;
    }

    [Export]
    public static int _commit(int fd)
    {
        Fds.GetValueOrDefault(fd)?.Stream?.Flush();
        return 0;
    }

    [Export]
    public static int _dup(int fd)
    {
        EnsureInit();
        return Fds.TryGetValue(fd, out var d) ? NewFd(d) : -1;
    }

    [Export]
    public static int _dup2(int a, int b)
    {
        EnsureInit();
        if (!Fds.TryGetValue(a, out var d))
        {
            return -1;
        }

        Fds[b] = d;
        return 0;
    }

    [Export]
    public static int _eof(int fd)
    {
        long p = LSeek(fd, 0, 1);
        return p >= 0 && Fds[fd].Stream!.Length <= p ? 1 : 0;
    }

    [Export]
    public static int _filelength(int fd) => (int)(Fds.GetValueOrDefault(fd)?.Stream?.Length ?? -1);

    [Export]
    public static long _filelengthi64(int fd) => Fds.GetValueOrDefault(fd)?.Stream?.Length ?? -1;

    [Export]
    public static uint _get_osfhandle(int fd)
    {
        EnsureInit();
        if (fd == 0)
        {
            return E.StdIn;
        }

        if (fd == 1)
        {
            return E.StdOut;
        }

        if (fd == 2)
        {
            return E.StdErr;
        }

        if (!Fds.TryGetValue(fd, out var d))
        {
            SetErrno(9);
            return 0xFFFFFFFF;
        }

        return E.Handles.Add(new FileObject { Stream = d.Stream, HostPath = d.HostPath, Console = d.Console });
    }

    [Export]
    public static int _isatty(int fd) => fd switch
    {
        0 => Console.IsInputRedirected ? 0 : 1,
        1 => Console.IsOutputRedirected ? 0 : 1,
        2 => Console.IsErrorRedirected ? 0 : 1,
        _ => Fds.GetValueOrDefault(fd)?.Console != null ? 1 : 0,
    };

    [Export]
    public static int _lseek(int fd, int off, int origin) => (int)LSeek(fd, off, origin);

    [Export]
    public static long _lseeki64(int fd, long off, int origin) => LSeek(fd, off, origin);

    [Export]
    public static int _open(uint name, int flags, int pmode) => OpenLow(A(name), flags);

    [Export]
    public static int _open_osfhandle(uint h, int flags)
    {
        EnsureInit();
        var fo = E.Handles.Get<FileObject>(h);
        if (fo == null)
        {
            return -1;
        }

        if (h == E.StdOut)
        {
            return 1;
        }

        if (h == E.StdErr)
        {
            return 2;
        }

        if (h == E.StdIn)
        {
            return 0;
        }

        return NewFd(new CrtFd { Stream = fo.Stream, Console = fo.Console, HostPath = fo.HostPath, Text = (flags & 0x8000) == 0 });
    }

    [Export]
    public static int _read(int fd, uint buf, uint n)
    {
        EnsureInit();
        if (!Fds.TryGetValue(fd, out var d))
        {
            SetErrno(9);
            return -1;
        }

        var tmp = new byte[n];
        int got;
        if (d.Console != null)
        {
            got = E.Console.Read(tmp, crlf: false);
        }
        else
        {
            got = d.Stream?.Read(tmp, 0, (int)n) ?? 0;
        }

        M.Write(buf, tmp.AsSpan(0, got));
        return got;
    }

    [Export]
    public static int _setmode(int fd, int mode)
    {
        EnsureInit();
        if (!Fds.TryGetValue(fd, out var d))
        {
            return -1;
        }

        int old = d.Text ? 0x4000 : 0x8000;
        d.Text = (mode & 0x8000) == 0;
        return old;
    }

    [Export]
    public static int _sopen(uint name, int flags, int share, int pmode) => OpenLow(A(name), flags);

    [Export]
    public static int _sopen_s(uint pfd, uint name, int flags, int share, int pmode)
    {
        int fd = OpenLow(A(name), flags);
        M.Write32(pfd, (uint)fd);
        return fd < 0 ? GetErrno() : 0;
    }

    [Export]
    public static int _tell(int fd) => (int)LSeek(fd, 0, 1);

    [Export]
    public static long _telli64(int fd) => LSeek(fd, 0, 1);

    [Export]
    public static int _wopen(uint name, int flags, int pmode) => OpenLow(U(name), flags);

    [Export]
    public static int _write(int fd, uint buf, uint n)
    {
        EnsureInit();
        if (!Fds.TryGetValue(fd, out var d))
        {
            SetErrno(9);
            return -1;
        }

        return FdWrite(d, M.ReadBytes(buf, (int)n)) ? (int)n : -1;
    }

    [Export]
    public static int _wsopen(uint name, int flags, int share, int pmode) => OpenLow(U(name), flags);

    [Export]
    public static int _wsopen_s(uint pfd, uint name, int flags, int share, int pmode)
    {
        int fd = OpenLow(U(name), flags);
        M.Write32(pfd, (uint)fd);
        return fd < 0 ? GetErrno() : 0;
    }

    public sealed class CrtFd
    {
        public Stream? Stream;
        public ConsoleKind? Console;
        public bool Text = true;
        public bool Append;
        public string HostPath = string.Empty;
    }
}
