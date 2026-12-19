using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <summary>kernel32.dll: searching for files.</summary>
public static partial class Kernel32
{
    public static uint FindFirst(string winPattern, uint data, bool wide)
    {
        string host = E.Paths.ToHost(winPattern);
        string dir = Path.GetDirectoryName(host) is { Length: > 0 } d ? d : ".";
        string pat = Path.GetFileName(host);
        if (!Directory.Exists(dir))
        {
            return FailHandle(ERROR_PATH_NOT_FOUND);
        }

        var entries = new List<string>();
        if (pat is "*" or "*.*")
        {
            entries.Add(".");
            entries.Add("..");
        }

        var opts = new EnumerationOptions
        {
            MatchCasing = MatchCasing.CaseInsensitive,
            MatchType = MatchType.Win32,
            AttributesToSkip = 0,
        };
        try
        {
            entries.AddRange(Directory.EnumerateFileSystemEntries(dir, pat == "*.*" ? "*" : pat, opts).Select(Path.GetFileName)!);
        }
        catch (Exception ex)
        {
            return FailHandle(ErrorFromException(ex));
        }

        var en = entries.GetEnumerator();
        if (!en.MoveNext())
        {
            return FailHandle(ERROR_FILE_NOT_FOUND);
        }

        var fo = new FindObject
        {
            Entries = en,
            Dir = dir,
        };
        FillFindData(fo, data, wide);
        return E.Handles.Add(fo);
    }

    public static bool FindNext(uint h, uint data, bool wide)
    {
        var fo = E.Handles.Get<FindObject>(h);
        if (fo == null)
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        if (!fo.Entries.MoveNext())
        {
            return FailB(ERROR_NO_MORE_FILES);
        }

        FillFindData(fo, data, wide);
        return true;
    }

    public static void FillFindData(FindObject fo, uint d, bool wide)
    {
        string name = fo.Entries.Current;
        string full = Path.Combine(fo.Dir, name);
        FileSystemInfo info = Directory.Exists(full) ? new DirectoryInfo(full) : new FileInfo(full);
        M.Fill(d, 0, wide ? 592u : 320u);
        M.Write32(d, Attributes(info));
        M.Write64(d + 4, ToFileTime(info.CreationTimeUtc));
        M.Write64(d + 12, ToFileTime(info.LastAccessTimeUtc));
        M.Write64(d + 20, ToFileTime(info.LastWriteTimeUtc));
        long len = info is FileInfo fi && fi.Exists ? fi.Length : 0;
        M.Write32(d + 28, (uint)(len >> 32));
        M.Write32(d + 32, (uint)len);
        if (wide)
        {
            M.WriteUtf16(d + 44, name.Length > 259 ? name[..259] : name);
        }
        else
        {
            E.WriteAnsiString(d + 44, name.Length > 259 ? name[..259] : name);
        }
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static bool FindClose(uint h) => E.Handles.Close(h);

    [Export]
    public static uint FindFirstFileA(uint pattern, uint data) => FindFirst(A(pattern), data, false);

    [Export]
    public static uint FindFirstFileExA(uint pattern, uint level, uint data, uint op, uint filter, uint flags) => FindFirst(A(pattern), data, false);

    [Export]
    public static uint FindFirstFileExW(uint pattern, uint level, uint data, uint op, uint filter, uint flags) => FindFirst(U(pattern), data, true);

    [Export]
    public static uint FindFirstFileW(uint pattern, uint data) => FindFirst(U(pattern), data, true);

    [Export]
    public static bool FindNextFileA(uint h, uint data) => FindNext(h, data, false);

    [Export]
    public static bool FindNextFileW(uint h, uint data) => FindNext(h, data, true);
}
