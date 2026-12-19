using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: file status and searching for files.</content>
public static partial class Msvcrt
{
    public // stat variants: 0=_stat32 (36 B) 1=_stat32i64 (48) 2=_stat64i32 (48) 3=_stat64 (56)
    static int StatCore(string? winPath, CrtFd? fd, uint buf, int kind)
    {
        FileSystemInfo? info = null;
        bool isChar = false;
        if (winPath != null)
        {
            string h = E.Paths.ToHost(winPath.TrimEnd('\\', '/') is { Length: > 0 } t && !t.EndsWith(':') ? t : winPath);
            info = Directory.Exists(h) ? new DirectoryInfo(h) : new FileInfo(h);
            if (!info.Exists)
            {
                SetErrno(2);
                return -1;
            }
        }
        else if (fd != null)
        {
            if (fd.Console != null)
            {
                isChar = true;
            }
            else if (!string.IsNullOrEmpty(fd.HostPath))
            {
                info = new FileInfo(fd.HostPath);
            }
        }
        else
        {
            SetErrno(9);
            return -1;
        }

        ushort mode = isChar ? (ushort)0x2000 : info is DirectoryInfo ? (ushort)(0x4000 | 0x1ED) : (ushort)(0x8000 | 0x1A4);
        if (info is FileInfo fi0 && (fi0.Extension.Equals(".exe", StringComparison.OrdinalIgnoreCase) || fi0.Extension.Equals(".bat", StringComparison.OrdinalIgnoreCase)))
        {
            mode |= 0x49;
        }

        long size = info is FileInfo fi ? (fi.Exists ? fi.Length : fd?.Stream?.Length ?? 0) : 0;
        long at = info != null ? new DateTimeOffset(info.LastAccessTimeUtc).ToUnixTimeSeconds() : 0;
        long mt = info != null ? new DateTimeOffset(info.LastWriteTimeUtc).ToUnixTimeSeconds() : 0;
        long ct = info != null ? new DateTimeOffset(info.CreationTimeUtc).ToUnixTimeSeconds() : 0;
        int total = kind switch
        {
            0 => 36,
            3 => 56,
            _ => 48,
        };
        M.Fill(buf, 0, (uint)total);
        M.Write32(buf, 2); // st_dev (C:)
        M.Write16(buf + 6, mode); // st_mode
        M.Write16(buf + 8, 1); // st_nlink
        M.Write32(buf + 16, 2); // st_rdev
        switch (kind)
        {
            case 0:
                M.Write32(buf + 20, (uint)size);
                M.Write32(buf + 24, (uint)at);
                M.Write32(buf + 28, (uint)mt);
                M.Write32(buf + 32, (uint)ct);
                break;
            case 1:
                M.Write64(buf + 24, (ulong)size);
                M.Write32(buf + 32, (uint)at);
                M.Write32(buf + 36, (uint)mt);
                M.Write32(buf + 40, (uint)ct);
                break;
            case 2:
                M.Write32(buf + 20, (uint)size);
                M.Write64(buf + 24, (ulong)at);
                M.Write64(buf + 32, (ulong)mt);
                M.Write64(buf + 40, (ulong)ct);
                break;
            default:
                M.Write64(buf + 24, (ulong)size);
                M.Write64(buf + 32, (ulong)at);
                M.Write64(buf + 40, (ulong)mt);
                M.Write64(buf + 48, (ulong)ct);
                break;
        }

        return 0;
    }

    public // _findfirst/_findnext (io.h): _finddata32_t = attrib, time_create, time_access, time_write, size, name[260]
    sealed class CrtFind
    {
        public required List<string> Entries;
        public int Pos;
        public required string Dir;
    }

    public static readonly Dictionary<int, CrtFind> Finds = new();

    public static int FindFirstCore(string spec, uint data, int kind)
    {
        string host = E.Paths.ToHost(spec);
        string dir = Path.GetDirectoryName(host) is { Length: > 0 } d ? d : ".";
        string pat = Path.GetFileName(host);
        if (!Directory.Exists(dir))
        {
            SetErrno(2);
            return -1;
        }

        var list = new List<string>();
        if (pat is "*" or "*.*")
        {
            list.Add(".");
            list.Add("..");
        }

        var opts = new EnumerationOptions
        {
            MatchCasing = MatchCasing.CaseInsensitive,
            MatchType = MatchType.Win32,
            AttributesToSkip = 0,
        };
        list.AddRange(Directory.EnumerateFileSystemEntries(dir, pat == "*.*" ? "*" : pat, opts).Select(x => Path.GetFileName(x)));
        if (list.Count == 0)
        {
            SetErrno(2);
            return -1;
        }

        int h = Finds.Count == 0 ? 1 : Finds.Keys.Max() + 1;
        Finds[h] = new CrtFind
        {
            Entries = list,
            Dir = dir,
        };
        FillCrtFind(Finds[h], data, kind);
        return h;
    }

    public static int FindNextCore(int h, uint data, int kind)
    {
        if (!Finds.TryGetValue(h, out var f) || f.Pos >= f.Entries.Count)
        {
            SetErrno(2);
            return -1;
        }

        FillCrtFind(f, data, kind);
        return 0;
    }

    public static void FillCrtFind(CrtFind f, uint d, int kind)
    {
        string name = f.Entries[f.Pos++];
        string full = Path.Combine(f.Dir, name);
        FileSystemInfo info = Directory.Exists(full) ? new DirectoryInfo(full) : new FileInfo(full);
        uint attr = info is DirectoryInfo ? 0x10u : 0x20u;
        long size = info is FileInfo fi && fi.Exists ? fi.Length : 0;
        long c = new DateTimeOffset(info.CreationTimeUtc).ToUnixTimeSeconds(), a = new DateTimeOffset(info.LastAccessTimeUtc).ToUnixTimeSeconds(), w = new DateTimeOffset(info.LastWriteTimeUtc).ToUnixTimeSeconds();
        M.Write32(d, attr);
        uint nameOff;
        if (kind == 0)
        {
            M.Write32(d + 4, (uint)c);
            M.Write32(d + 8, (uint)a);
            M.Write32(d + 12, (uint)w);
            M.Write32(d + 16, (uint)size);
            nameOff = 20;
        }
        else
        {
            M.Write64(d + 8, (ulong)c);
            M.Write64(d + 16, (ulong)a);
            M.Write64(d + 24, (ulong)w);
            if (kind == 1)
            {
                M.Write32(d + 32, (uint)size);
                nameOff = 36;
            }
            else
            {
                M.Write64(d + 32, (ulong)size);
                nameOff = 40;
            }
        }

        E.WriteAnsiString(d + nameOff, name.Length > 259 ? name[..259] : name);
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static int _findclose(int h) => Finds.Remove(h) ? 0 : -1;

    [Export("_findfirst")]
    [Export("_findfirst32")]
    public static int _findfirst(uint spec, uint data) => FindFirstCore(A(spec), data, 0);

    [Export("_findfirst64")]
    [Export("_findfirsti64")]
    public static int _findfirst64(uint spec, uint data) => FindFirstCore(A(spec), data, 2);

    [Export("_findfirst64i32")]
    public static int _findfirst64i32(uint spec, uint data) => FindFirstCore(A(spec), data, 1);

    [Export("_findnext")]
    [Export("_findnext32")]
    public static int _findnext(int h, uint data) => FindNextCore(h, data, 0);

    [Export("_findnext64")]
    [Export("_findnexti64")]
    public static int _findnext64(int h, uint data) => FindNextCore(h, data, 2);

    [Export("_findnext64i32")]
    public static int _findnext64i32(int h, uint data) => FindNextCore(h, data, 1);

    [Export("_fstat")]
    [Export("_fstat32")]
    public static int _fstat(int fd, uint buf)
    {
        EnsureInit();
        return StatCore(null, Fds.GetValueOrDefault(fd), buf, 0);
    }

    [Export]
    public static int _fstat32i64(int fd, uint buf)
    {
        EnsureInit();
        return StatCore(null, Fds.GetValueOrDefault(fd), buf, 1);
    }

    [Export]
    public static int _fstat64(int fd, uint buf)
    {
        EnsureInit();
        return StatCore(null, Fds.GetValueOrDefault(fd), buf, 3);
    }

    [Export("_fstat64i32")]
    [Export("_fstati64")]
    public static int _fstat64i32(int fd, uint buf)
    {
        EnsureInit();
        return StatCore(null, Fds.GetValueOrDefault(fd), buf, 2);
    }

    [Export("_stat")]
    [Export("_stat32")]
    public static int _stat(uint p, uint buf) => StatCore(A(p), null, buf, 0);

    [Export]
    public static int _stat32i64(uint p, uint buf) => StatCore(A(p), null, buf, 1);

    [Export]
    public static int _stat64(uint p, uint buf) => StatCore(A(p), null, buf, 3);

    [Export("_stat64i32")]
    [Export("_stati64")]
    public static int _stat64i32(uint p, uint buf) => StatCore(A(p), null, buf, 2);

    [Export("_wstat")]
    [Export("_wstat32")]
    public static int _wstat(uint p, uint buf) => StatCore(U(p), null, buf, 0);

    [Export]
    public static int _wstat64(uint p, uint buf) => StatCore(U(p), null, buf, 3);

    [Export]
    public static int _wstat64i32(uint p, uint buf) => StatCore(U(p), null, buf, 2);
}
