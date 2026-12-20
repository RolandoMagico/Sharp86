using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: path names, the current and temporary directory.</content>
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

    /// <summary>GetCurrentDirectoryA, GetCurrentDirectoryW: returns the current directory.</summary>
    [ExportAnsiAndWide]
    public static uint GetCurrentDirectory(uint size, uint buf, bool wide) => Out(E.Paths.ToWin(Directory.GetCurrentDirectory()), buf, size, wide);

    /// <summary>GetFinalPathNameByHandleA, GetFinalPathNameByHandleW: returns the path of an open file.</summary>
    [ExportAnsiAndWide]
    public static uint GetFinalPathNameByHandle(uint h, uint buf, uint size, uint flags, bool wide) => FinalPath(h, buf, size, wide);

    /// <summary>GetFullPathNameA, GetFullPathNameW: returns the absolute path of a file.</summary>
    [ExportAnsiAndWide]
    public static uint GetFullPathName(uint name, uint size, uint buf, uint filePart, bool wide)
    {
        string full = FullWinPath(Utf16OrAnsi(name, wide));
        uint r = Out(full, buf, size, wide);
        if (filePart != 0 && r < size)
        {
            int idx = full.LastIndexOf('\\');
            M.Write32(filePart, idx >= 0 && idx < full.Length - 1 ? buf + ((uint)(idx + 1) * CharSize(wide)) : 0);
        }

        return r;
    }

    /// <summary>GetLongPathNameA, GetLongPathNameW: returns the long form of a path.</summary>
    [ExportAnsiAndWide]
    public static uint GetLongPathName(uint src, uint dst, uint size, bool wide) => Out(Utf16OrAnsi(src, wide), dst, size, wide);

    /// <summary>GetShortPathNameA, GetShortPathNameW: returns the short form of a path.</summary>
    [ExportAnsiAndWide]
    public static uint GetShortPathName(uint src, uint dst, uint size, bool wide) => Out(Utf16OrAnsi(src, wide), dst, size, wide);

    /// <summary>GetTempFileNameA, GetTempFileNameW: creates a name for a temporary file.</summary>
    [ExportAnsiAndWide]
    public static uint GetTempFileName(uint path, uint prefix, uint unique, uint buf, bool wide) => TempName(Utf16OrAnsi(path, wide), Utf16OrAnsi(prefix, wide), unique, buf, wide);

    /// <summary>GetTempPathA, GetTempPathW: returns the directory for temporary files.</summary>
    [ExportAnsiAndWide]
    public static uint GetTempPath(uint size, uint buf, bool wide) => Out(@"C:\windows\temp\", buf, size, wide);

    /// <summary>SearchPathA, SearchPathW: searches a file in a list of directories.</summary>
    [ExportAnsiAndWide]
    public static uint SearchPath(uint path, uint file, uint ext, uint size, uint buf, uint filePart, bool wide) => SearchCore(path == 0 ? null : Utf16OrAnsi(path, wide), Utf16OrAnsi(file, wide), ext == 0 ? null : Utf16OrAnsi(ext, wide), size, buf, filePart, wide);

    /// <summary>SetCurrentDirectoryA, SetCurrentDirectoryW: changes the current directory.</summary>
    [ExportAnsiAndWide]
    public static bool SetCurrentDirectory(uint p, bool wide) => SetCwd(Utf16OrAnsi(p, wide));
}
