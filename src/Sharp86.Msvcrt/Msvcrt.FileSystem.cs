using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>msvcrt.dll: files, directories and paths.</content>
public static partial class Msvcrt
{
    public static int RemoveCore(string w)
    {
        string h = E.Paths.ToHost(w);
        if (!File.Exists(h))
        {
            SetErrno(2);
            return -1;
        }

        try
        {
            File.Delete(h);
            return 0;
        }
        catch
        {
            SetErrno(13);
            return -1;
        }
    }

    public static int RenameCore(string a, string b)
    {
        try
        {
            string ha = E.Paths.ToHost(a), hb = E.Paths.ToHost(b);
            if (Directory.Exists(ha))
            {
                Directory.Move(ha, hb);
            }
            else
            {
                File.Move(ha, hb, false);
            }

            return 0;
        }
        catch (FileNotFoundException)
        {
            SetErrno(2);
            return -1;
        }
        catch
        {
            SetErrno(13);
            return -1;
        }
    }

    public static int AccessCore(string w)
    {
        string h = E.Paths.ToHost(w);
        if (File.Exists(h) || Directory.Exists(h))
        {
            return 0;
        }

        SetErrno(2);
        return -1;
    }

    public static int DirCore(string w, bool create)
    {
        string h = E.Paths.ToHost(w);
        try
        {
            if (create)
            {
                if (Directory.Exists(h) || File.Exists(h))
                {
                    SetErrno(17);
                    return -1;
                }

                Directory.CreateDirectory(h);
            }
            else
            {
                Directory.Delete(h);
            }

            return 0;
        }
        catch
        {
            SetErrno(create ? 2 : 41);
            return -1;
        }
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static int remove(uint p) => RemoveCore(A(p));

    [Export]
    public static int rename(uint a, uint b) => RenameCore(A(a), A(b));

    [Export]
    public static int _access(uint p, int mode) => AccessCore(A(p));

    [Export]
    public static int _access_s(uint p, int mode) => AccessCore(A(p)) == 0 ? 0 : 2;

    [Export]
    public static int _chdir(uint p) => Kernel32.SetCurrentDirectory(p, false) ? 0 : -1;

    [Export]
    public static int _chmod(uint p, int mode) => AccessCore(A(p));

    [Export]
    public static uint _fullpath(uint buf, uint path, uint size)
    {
        string full = Kernel32.FullWinPath(A(path));
        if (buf == 0)
        {
            return Kernel32.AllocAnsiCp(full);
        }

        E.WriteAnsiString(buf, full);
        return buf;
    }

    [Export]
    public static uint _getcwd(uint buf, int size)
    {
        string cwd = E.Paths.ToWin(Directory.GetCurrentDirectory());
        if (buf == 0)
        {
            return Kernel32.AllocAnsiCp(cwd);
        }

        if (Emulator.Ansi.GetByteCount(cwd) + 1 > size)
        {
            SetErrno(34);
            return 0;
        }

        E.WriteAnsiString(buf, cwd);
        return buf;
    }

    [Export]
    public static uint _getdcwd(int drive, uint buf, int size) => _getcwd(buf, size);

    [Export]
    public static int _getdrive() => 3;

    [Export]
    public static uint _getdrives() => Kernel32.GetLogicalDrives();

    [Export]
    public static void _makepath(uint buf, uint drive, uint dir, uint fname, uint ext)
    {
        var sb = new StringBuilder();
        if (drive != 0 && M.Read8(drive) != 0)
        {
            sb.Append(A(drive));
            if (!sb.ToString().EndsWith(':'))
            {
                sb.Append(':');
            }
        }

        if (dir != 0 && M.Read8(dir) != 0)
        {
            sb.Append(A(dir));
            if (sb[^1] != '\\' && sb[^1] != '/')
            {
                sb.Append('\\');
            }
        }

        if (fname != 0)
        {
            sb.Append(A(fname));
        }

        if (ext != 0 && M.Read8(ext) != 0)
        {
            string e = A(ext);
            if (!e.StartsWith('.'))
            {
                sb.Append('.');
            }

            sb.Append(e);
        }

        E.WriteAnsiString(buf, sb.ToString());
    }

    [Export]
    public static int _makepath_s(uint buf, uint size, uint drive, uint dir, uint fname, uint ext)
    {
        _makepath(buf, drive, dir, fname, ext);
        return 0;
    }

    [Export]
    public static int _mkdir(uint p) => DirCore(A(p), true);

    [Export]
    public static int _rmdir(uint p) => DirCore(A(p), false);

    [Export]
    public static void _splitpath(uint path, uint drive, uint dir, uint fname, uint ext)
    {
        string p = A(path);
        string d = p.Length >= 2 && p[1] == ':' ? p[..2] : string.Empty;
        string rest = p[d.Length..];
        int slash = rest.LastIndexOfAny(['\\', '/']);
        string di = slash >= 0 ? rest[..(slash + 1)] : string.Empty;
        string file = rest[(slash + 1)..];
        int dot = file.LastIndexOf('.');
        string fn = dot >= 0 ? file[..dot] : file, ex = dot >= 0 ? file[dot..] : string.Empty;
        if (drive != 0)
        {
            E.WriteAnsiString(drive, d);
        }

        if (dir != 0)
        {
            E.WriteAnsiString(dir, di);
        }

        if (fname != 0)
        {
            E.WriteAnsiString(fname, fn);
        }

        if (ext != 0)
        {
            E.WriteAnsiString(ext, ex);
        }
    }

    [Export]
    public static int _splitpath_s(uint path, uint drive, uint ds, uint dir, uint dirs, uint fname, uint fs, uint ext, uint es)
    {
        _splitpath(path, drive, dir, fname, ext);
        return 0;
    }

    [Export]
    public static int _umask(int m) => 0;

    [Export]
    public static int _unlink(uint p) => RemoveCore(A(p));

    [Export]
    public static int _waccess(uint p, int mode) => AccessCore(U(p));

    [Export]
    public static int _wchdir(uint p) => Kernel32.SetCurrentDirectory(p, true) ? 0 : -1;

    [Export]
    public static int _wchmod(uint p, int mode) => AccessCore(U(p));

    [Export]
    public static uint _wgetcwd(uint buf, int size)
    {
        string cwd = E.Paths.ToWin(Directory.GetCurrentDirectory());
        if (buf == 0)
        {
            return E.AllocUtf16(cwd);
        }

        if (cwd.Length + 1 > size)
        {
            SetErrno(34);
            return 0;
        }

        M.WriteUtf16(buf, cwd);
        return buf;
    }

    [Export]
    public static int _wmkdir(uint p) => DirCore(U(p), true);

    [Export]
    public static int _wremove(uint p) => RemoveCore(U(p));

    [Export]
    public static int _wrename(uint a, uint b) => RenameCore(U(a), U(b));

    [Export]
    public static int _wrmdir(uint p) => DirCore(U(p), false);

    [Export]
    public static int _wunlink(uint p) => RemoveCore(U(p));
}
