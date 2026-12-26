using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: opening, reading and writing files, pipes and handles.</content>
public static partial class Kernel32
{
    public const uint GENERIC_READ = 0x80000000;
    public const uint GENERIC_WRITE = 0x40000000;

    public static uint CreateFileCore(string winPath, uint access, uint disp, uint flags)
    {
        string host = E.Paths.ToHost(winPath);
        if (host is "CON" or "CONOUT$")
        {
            return E.Handles.Add(new FileObject { Console = ConsoleKind.Out });
        }

        if (host == "CONIN$")
        {
            return E.Handles.Add(new FileObject { Console = ConsoleKind.In });
        }

        if (host == "NUL")
        {
            return E.Handles.Add(new FileObject { Stream = Stream.Null, HostPath = "NUL" });
        }

        try
        {
            if (Directory.Exists(host))
            {
                if ((flags & 0x02000000) == 0)
                {
                    return FailHandle(ERROR_ACCESS_DENIED); // FILE_FLAG_BACKUP_SEMANTICS missing
                }

                return E.Handles.Add(new FileObject { HostPath = host, IsDirectory = true });
            }

            bool exists = File.Exists(host);
            FileMode mode = disp switch
            {
                1 => FileMode.CreateNew, // CREATE_NEW
                2 => FileMode.Create, // CREATE_ALWAYS
                3 => FileMode.Open, // OPEN_EXISTING
                4 => FileMode.OpenOrCreate, // OPEN_ALWAYS
                5 => FileMode.Truncate, // TRUNCATE_EXISTING
                _ => FileMode.Open,
            };
            bool write = (access & (GENERIC_WRITE | 0x10000000 | 0x2 | 0x4 | 0x100)) != 0;
            bool read = (access & (GENERIC_READ | 0x10000000 | 0x1)) != 0 || !write;
            FileAccess fa = read && write ? FileAccess.ReadWrite : write ? FileAccess.Write : FileAccess.Read;
            if (fa == FileAccess.Read && mode is FileMode.Create or FileMode.CreateNew or FileMode.OpenOrCreate or FileMode.Truncate)
            {
                fa = FileAccess.ReadWrite;
            }

            var fs = new FileStream(host, mode, fa, FileShare.ReadWrite | FileShare.Delete);
            uint h = E.Handles.Add(new FileObject { Stream = fs, HostPath = host, DeleteOnClose = (flags & 0x04000000) != 0 });
            E.LastError = exists && (disp == 2 || disp == 4) ? ERROR_ALREADY_EXISTS : 0;
            return h;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (E.Options.Trace)
            {
                E.Log($"[file] CreateFile(\"{winPath}\" -> \"{host}\") failed: {ex.Message}");
            }

            return FailHandle(File.Exists(host) && disp == 1 ? ERROR_FILE_EXISTS : ErrorFromException(ex));
        }
    }

    /// <summary>Opens, creates, tests or deletes a file (OpenFile, LZOpenFile).</summary>
    public static uint OpenFileCore(string file, uint ofs, uint style)
    {
        // OFSTRUCT: cBytes, fFixedDisk, nErrCode, Reserved1, Reserved2, szPathName[128]
        const uint OF_WRITE = 0x1, OF_READWRITE = 0x2, OF_PARSE = 0x100, OF_DELETE = 0x200, OF_CREATE = 0x1000, OF_EXIST = 0x4000;
        M.Fill(ofs, 0, 136);
        M.Write8(ofs, 136);
        M.Write8(ofs + 1, 1);
        OutA(FullWinPath(file), ofs + 8, 128);
        if ((style & OF_PARSE) != 0)
        {
            return 0;
        }

        if ((style & OF_DELETE) != 0)
        {
            if (DeleteFileCore(file))
            {
                return 1;
            }

            M.Write16(ofs + 2, (ushort)E.LastError);
            return 0xFFFFFFFF;
        }

        uint access = (style & 3) == OF_WRITE ? 0x40000000u : (style & 3) == OF_READWRITE ? 0xC0000000u : 0x80000000u;
        uint h = CreateFileCore(file, access, (style & OF_CREATE) != 0 ? 2u : 3u, 0x80);
        if (h == 0xFFFFFFFF)
        {
            M.Write16(ofs + 2, (ushort)E.LastError);
            return 0xFFFFFFFF; // HFILE_ERROR
        }

        if ((style & OF_EXIST) != 0)
        {
            E.Handles.Close(h);
            return 1;
        }

        return h;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static bool AreFileApisANSI() => true;

    [Export]
    public static uint CreateFile2(uint name, uint access, uint share, uint disp, uint ext) => CreateFileCore(U(name), access, disp, 0);

    /// <summary>CreateFileA, CreateFileW: opens or creates a file.</summary>
    [ExportAnsiAndWide]
    public static uint CreateFile(uint name, uint access, uint share, uint sa, uint disp, uint flags, uint tmpl, bool wide) => CreateFileCore(Utf16OrAnsi(name, wide), access, disp, flags);

    [Export]
    public static bool CreatePipe(uint pr, uint pw, uint sa, uint size)
    {
        var ms = new MemoryStream();
        uint h1 = E.Handles.Add(new FileObject { Stream = ms }), h2 = E.Handles.Add(new FileObject { Stream = ms });
        M.Write32(pr, h1);
        M.Write32(pw, h2);
        return true;
    }

    [Export]
    public static bool FlushFileBuffers(uint h)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f?.Console != null)
        {
            E.Console.Flush();
        }
        else
        {
            f?.Stream?.Flush();
        }

        return f != null || FailB(ERROR_INVALID_HANDLE);
    }

    [Export]
    public static bool GetFileInformationByHandle(uint h, uint p)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f == null)
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        M.Fill(p, 0, 52);
        if (f.Console != null)
        {
            return true;
        }

        FileSystemInfo info = f.IsDirectory ? new DirectoryInfo(f.HostPath) : new FileInfo(f.HostPath);
        M.Write32(p, Attributes(info));
        M.Write64(p + 4, ToFileTime(info.CreationTimeUtc));
        M.Write64(p + 12, ToFileTime(info.LastAccessTimeUtc));
        M.Write64(p + 20, ToFileTime(info.LastWriteTimeUtc));
        M.Write32(p + 28, 0x1234ABCD);
        long len = info is FileInfo fi ? fi.Length : 0;
        M.Write32(p + 32, (uint)(len >> 32));
        M.Write32(p + 36, (uint)len);
        M.Write32(p + 40, 1);
        uint hash = (uint)f.HostPath.GetHashCode();
        M.Write32(p + 48, hash);
        return true;
    }

    [Export]
    public static bool GetFileInformationByHandleEx(uint h, uint cls, uint info, uint size)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f == null)
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        M.Fill(info, 0, size);
        if (cls == 1 && f.Stream != null)
        {
            // FileStandardInfo
            M.Write64(info, (ulong)f.Stream.Length);
            M.Write64(info + 8, (ulong)f.Stream.Length);
            M.Write32(info + 16, 1);
        }

        return true;
    }

    [Export]
    public static uint GetFileSize(uint h, uint pHigh)
    {
        var s = E.Handles.Get<FileObject>(h)?.Stream;
        if (s == null)
        {
            E.LastError = ERROR_INVALID_HANDLE;
            return 0xFFFFFFFF;
        }

        long len = s.Length;
        M.WriteOptional32(pHigh, (uint)(len >> 32));

        E.LastError = 0;
        return (uint)len;
    }

    [Export]
    public static bool GetFileSizeEx(uint h, uint p)
    {
        var s = E.Handles.Get<FileObject>(h)?.Stream;
        if (s == null)
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        M.Write64(p, (ulong)s.Length);
        return true;
    }

    [Export]
    public static bool GetFileTime(uint h, uint c, uint a, uint w)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f == null || string.IsNullOrEmpty(f.HostPath))
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        var info = new FileInfo(f.HostPath);
        M.WriteOptional64(c, ToFileTime(info.CreationTimeUtc));
        M.WriteOptional64(a, ToFileTime(info.LastAccessTimeUtc));
        M.WriteOptional64(w, ToFileTime(info.LastWriteTimeUtc));

        return true;
    }

    [Export]
    public static uint GetFileType(uint h)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f == null)
        {
            return Fail(ERROR_INVALID_HANDLE);
        }

        if (f.Console is ConsoleKind k)
        {
            bool redirected = k switch
            {
                ConsoleKind.In => Console.IsInputRedirected,
                ConsoleKind.Out => Console.IsOutputRedirected,
                _ => Console.IsErrorRedirected,
            };
            return redirected ? 3u : 2u; // FILE_TYPE_PIPE / FILE_TYPE_CHAR
        }

        return 1; // FILE_TYPE_DISK
    }

    [Export]
    public static bool LockFile(uint h, uint a, uint b, uint c, uint d) => true;

    [Export]
    public static bool LockFileEx(uint h, uint flags, uint res, uint lo, uint hi, uint ov) => true;

    /// <summary>Opens, creates, tests or deletes a file (16-bit compatible API).</summary>
    [Export]
    public static uint OpenFile(uint name, uint ofs, uint style) => OpenFileCore(A(name), ofs, style);

    [Export]
    public static bool ReadFile(uint h, uint buf, uint n, uint pRead, uint overlapped)
    {
        M.WriteOptional32(pRead, 0);

        var f = E.Handles.Get<FileObject>(h);
        if (f == null)
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        int got;
        var tmp = new byte[n];
        if (f.Console != null)
        {
            got = E.Console.Read(tmp);
        }
        else if (f.Stream != null)
        {
            try
            {
                got = f.Stream.Read(tmp, 0, (int)n);
            }
            catch (Exception ex) when (ex is IOException or NotSupportedException)
            {
                return FailB(ERROR_ACCESS_DENIED);
            }
        }
        else
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        M.Write(buf, tmp.AsSpan(0, got));
        M.WriteOptional32(pRead, (uint)got);

        return true;
    }

    [Export]
    public static bool SetEndOfFile(uint h)
    {
        var s = E.Handles.Get<FileObject>(h)?.Stream;
        if (s == null)
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        s.SetLength(s.Position);
        return true;
    }

    [Export]
    public static void SetFileApisToANSI()
    {
    }

    [Export]
    public static void SetFileApisToOEM()
    {
    }

    [Export]
    public static bool SetFileInformationByHandle(uint h, uint cls, uint info, uint size)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f == null)
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        if (cls == 4 && M.Read8(info) != 0)
        {
            f.DeleteOnClose = true; // FileDispositionInfo
        }

        if (cls == 6 && f.Stream != null)
        {
            f.Stream.SetLength((long)M.Read64(info)); // FileEndOfFileInfo
        }

        return true;
    }

    [Export]
    public static uint SetFilePointer(uint h, int dist, uint pHigh, uint method)
    {
        long off = pHigh != 0 ? ((long)(int)M.Read32(pHigh) << 32) | (uint)dist : dist;
        if (!Seek(h, off, method, out long pos))
        {
            return 0xFFFFFFFF;
        }

        M.WriteOptional32(pHigh, (uint)(pos >> 32));

        E.LastError = 0;
        return (uint)pos;
    }

    [Export]
    public static bool SetFilePointerEx(uint h, long dist, uint pNew, uint method)
    {
        if (!Seek(h, dist, method, out long pos))
        {
            return false;
        }

        M.WriteOptional64(pNew, (ulong)pos);
        return true;
    }

    [Export]
    public static bool SetFileTime(uint h, uint c, uint a, uint w)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f == null)
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        try
        {
            if (w != 0)
            {
                File.SetLastWriteTimeUtc(f.HostPath, FromFileTime(M.Read64(w)));
            }
        }
        catch
        {
        }

        return true;
    }

    [Export]
    public static bool UnlockFile(uint h, uint a, uint b, uint c, uint d) => true;

    [Export]
    public static bool UnlockFileEx(uint h, uint res, uint lo, uint hi, uint ov) => true;

    [Export]
    public static bool WriteFile(uint h, uint buf, uint n, uint pWritten, uint overlapped)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f == null)
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        var data = M.ReadBytes(buf, (int)n);
        if (f.Console is ConsoleKind k)
        {
            E.Console.Write(k == ConsoleKind.Err, data);
        }
        else if (f.Stream != null)
        {
            try
            {
                f.Stream.Write(data);
            }
            catch (Exception ex) when (ex is IOException or NotSupportedException)
            {
                return FailB(ERROR_ACCESS_DENIED);
            }
        }
        else
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        M.WriteOptional32(pWritten, n);

        return true;
    }

    /// <summary>
    /// Moves the file position. A position before the start of the file is an error the program can handle: fopen with
    /// "w+" of Microsoft's C runtime seeks to 1 byte before the end even in an empty file and expects ERROR_NEGATIVE_SEEK.
    /// </summary>
    private static bool Seek(uint h, long offset, uint method, out long position)
    {
        position = 0;
        var s = E.Handles.Get<FileObject>(h)?.Stream;
        if (s == null)
        {
            return FailB(ERROR_INVALID_HANDLE);
        }

        try
        {
            position = s.Seek(offset, (SeekOrigin)method);
            return true;
        }
        catch (IOException)
        {
            return FailB(ERROR_NEGATIVE_SEEK);
        }
    }
}
