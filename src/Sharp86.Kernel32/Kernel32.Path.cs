using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>kernel32.dll: path names, the current and temporary directory.</summary>
public static partial class Kernel32
{
    public static uint FinalPath(uint h, uint buf, uint size, bool wide)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f == null || string.IsNullOrEmpty(f.HostPath))
        {
            return Fail(ERROR_INVALID_HANDLE);
        }

        string p = @"\\?\" + E.Paths.ToWin(f.HostPath);
        return wide ? OutW(p, buf, size) : OutA(p, buf, size);
    }

    public static uint SearchCore(string? path, string file, string? ext, uint size, uint buf, uint filePart, bool wide)
    {
        var dirs = path != null ? path.Split(';', StringSplitOptions.RemoveEmptyEntries).ToList() : [E.Paths.ToWin(Path.GetDirectoryName(E.MainModule.HostPath)!), E.Paths.ToWin(Directory.GetCurrentDirectory()), @"C:\windows\system32", @"C:\windows"];
        var names = new List<string>
        {
            file,
        };
        if (ext != null && !Path.HasExtension(file))
        {
            names.Insert(0, file + ext);
        }

        foreach (var d in dirs)
        {
            foreach (var n in names)
            {
                string win = n.Contains(':') || n.StartsWith('\\') ? n : d.TrimEnd('\\') + "\\" + n;
                if (File.Exists(E.Paths.ToHost(win)))
                {
                    string full = FullWinPath(win);
                    uint r = wide ? OutW(full, buf, size) : OutA(full, buf, size);
                    if (filePart != 0 && r < size)
                    {
                        M.Write32(filePart, buf + ((uint)(full.LastIndexOf('\\') + 1) * (wide ? 2u : 1u)));
                    }

                    return r;
                }
            }
        }

        return Fail(ERROR_FILE_NOT_FOUND);
    }

    public static bool SetCwd(string w)
    {
        string h = E.Paths.ToHost(w);
        if (!Directory.Exists(h))
        {
            return FailB(ERROR_PATH_NOT_FOUND);
        }

        Directory.SetCurrentDirectory(h);
        return true;
    }

    public static string FullWinPath(string w)
    {
        string host = E.Paths.ToHost(w);
        if (host is "CON" or "NUL" or "CONIN$" or "CONOUT$")
        {
            return @"\\.\" + host;
        }

        return E.Paths.ToWin(Path.GetFullPath(host));
    }

    public static uint TempName(string dir, string prefix, uint unique, uint buf, bool wide)
    {
        uint n = unique != 0 ? unique : (uint)Random.Shared.Next(1, 0xFFFF);
        string name = dir.TrimEnd('\\') + "\\" + (prefix.Length > 3 ? prefix[..3] : prefix) + n.ToString("X4") + ".tmp";
        if (unique == 0)
        {
            try
            {
                File.WriteAllBytes(E.Paths.ToHost(name), []);
            }
            catch
            {
            }
        }

        if (wide)
        {
            M.WriteUtf16(buf, name);
        }
        else
        {
            E.WriteAnsiString(buf, name);
        }

        return n;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static uint GetCurrentDirectoryA(uint size, uint buf) => OutA(E.Paths.ToWin(Directory.GetCurrentDirectory()), buf, size);

    [Export]
    public static uint GetCurrentDirectoryW(uint size, uint buf) => OutW(E.Paths.ToWin(Directory.GetCurrentDirectory()), buf, size);

    [Export]
    public static uint GetFinalPathNameByHandleA(uint h, uint buf, uint size, uint flags) => FinalPath(h, buf, size, false);

    [Export]
    public static uint GetFinalPathNameByHandleW(uint h, uint buf, uint size, uint flags) => FinalPath(h, buf, size, true);

    [Export]
    public static uint GetFullPathNameA(uint name, uint size, uint buf, uint filePart)
    {
        string full = FullWinPath(A(name));
        uint r = OutA(full, buf, size);
        if (filePart != 0 && r < size)
        {
            int idx = full.LastIndexOf('\\');
            M.Write32(filePart, idx >= 0 && idx < full.Length - 1 ? buf + (uint)Emulator.Ansi.GetByteCount(full[..(idx + 1)]) : 0);
        }

        return r;
    }

    [Export]
    public static uint GetFullPathNameW(uint name, uint size, uint buf, uint filePart)
    {
        string full = FullWinPath(U(name));
        uint r = OutW(full, buf, size);
        if (filePart != 0 && r < size)
        {
            int idx = full.LastIndexOf('\\');
            M.Write32(filePart, idx >= 0 && idx < full.Length - 1 ? buf + ((uint)(idx + 1) * 2) : 0);
        }

        return r;
    }

    [Export]
    public static uint GetLongPathNameA(uint src, uint dst, uint size) => OutA(A(src), dst, size);

    [Export]
    public static uint GetLongPathNameW(uint src, uint dst, uint size) => OutW(U(src), dst, size);

    [Export]
    public static uint GetShortPathNameA(uint src, uint dst, uint size) => OutA(A(src), dst, size);

    [Export]
    public static uint GetShortPathNameW(uint src, uint dst, uint size) => OutW(U(src), dst, size);

    [Export]
    public static uint GetTempFileNameA(uint path, uint prefix, uint unique, uint buf) => TempName(A(path), A(prefix), unique, buf, false);

    [Export]
    public static uint GetTempFileNameW(uint path, uint prefix, uint unique, uint buf) => TempName(U(path), U(prefix), unique, buf, true);

    [Export]
    public static uint GetTempPathA(uint size, uint buf) => OutA(@"C:\windows\temp\", buf, size);

    [Export]
    public static uint GetTempPathW(uint size, uint buf) => OutW(@"C:\windows\temp\", buf, size);

    [Export]
    public static uint SearchPathA(uint path, uint file, uint ext, uint size, uint buf, uint filePart) => SearchCore(path == 0 ? null : A(path), A(file), ext == 0 ? null : A(ext), size, buf, filePart, false);

    [Export]
    public static uint SearchPathW(uint path, uint file, uint ext, uint size, uint buf, uint filePart) => SearchCore(path == 0 ? null : U(path), U(file), ext == 0 ? null : U(ext), size, buf, filePart, true);

    [Export]
    public static bool SetCurrentDirectoryA(uint p) => SetCwd(A(p));

    [Export]
    public static bool SetCurrentDirectoryW(uint p) => SetCwd(U(p));
}
