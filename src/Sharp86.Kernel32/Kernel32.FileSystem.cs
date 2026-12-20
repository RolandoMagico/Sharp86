using Sharp86.Runtime;
using static Sharp86.Api.W;

namespace Sharp86.Dlls;

/// <content>kernel32.dll: copying, moving, deleting and attributes of files and directories.</content>
public static partial class Kernel32
{
    public static bool DiskFree(uint avail, uint total, uint free)
    {
        var d = new DriveInfo(E.Paths.CDrive);
        if (avail != 0)
        {
            M.Write64(avail, (ulong)d.AvailableFreeSpace);
        }

        if (total != 0)
        {
            M.Write64(total, (ulong)d.TotalSize);
        }

        if (free != 0)
        {
            M.Write64(free, (ulong)d.TotalFreeSpace);
        }

        return true;
    }

    public static uint Attributes(FileSystemInfo i)
    {
        if (i is DirectoryInfo)
        {
            return 0x10;
        }

        uint a = 0x20;
        if (i is FileInfo fi && fi.IsReadOnly)
        {
            a |= 1;
        }

        if (i.Name.StartsWith('.'))
        {
            a |= 2;
        }

        return a;
    }

    public static bool DeleteFileCore(string w)
    {
        string h = E.Paths.ToHost(w);
        if (!File.Exists(h))
        {
            return FailB(ERROR_FILE_NOT_FOUND);
        }

        try
        {
            File.Delete(h);
            return true;
        }
        catch (Exception ex)
        {
            return FailB(ErrorFromException(ex));
        }
    }

    public static bool MoveCore(string from, string? to, uint flags)
    {
        try
        {
            string f = E.Paths.ToHost(from);
            if (to == null)
            {
                File.Delete(f);
                return true;
            }

            string t = E.Paths.ToHost(to);
            if (Directory.Exists(f))
            {
                Directory.Move(f, t);
            }
            else
            {
                File.Move(f, t, (flags & 1) != 0);
            }

            return true;
        }
        catch (Exception ex)
        {
            return FailB(ErrorFromException(ex));
        }
    }

    public static bool CopyCore(string a, string b, bool failIfExists)
    {
        try
        {
            File.Copy(E.Paths.ToHost(a), E.Paths.ToHost(b), !failIfExists);
            return true;
        }
        catch (Exception ex)
        {
            return FailB(ErrorFromException(ex));
        }
    }

    public static bool CreateDirCore(string w)
    {
        string h = E.Paths.ToHost(w);
        if (Directory.Exists(h) || File.Exists(h))
        {
            return FailB(ERROR_ALREADY_EXISTS);
        }

        if (!Directory.Exists(Path.GetDirectoryName(h.TrimEnd('/')) ?? "/"))
        {
            return FailB(ERROR_PATH_NOT_FOUND);
        }

        try
        {
            Directory.CreateDirectory(h);
            return true;
        }
        catch (Exception ex)
        {
            return FailB(ErrorFromException(ex));
        }
    }

    public static bool RemoveDirCore(string w)
    {
        string h = E.Paths.ToHost(w);
        if (!Directory.Exists(h))
        {
            return FailB(ERROR_PATH_NOT_FOUND);
        }

        if (Directory.EnumerateFileSystemEntries(h).Any())
        {
            return FailB(ERROR_DIR_NOT_EMPTY);
        }

        try
        {
            Directory.Delete(h);
            return true;
        }
        catch (Exception ex)
        {
            return FailB(ErrorFromException(ex));
        }
    }

    public static uint AttrCore(string w)
    {
        string h = E.Paths.ToHost(w);
        if (Directory.Exists(h))
        {
            return 0x10;
        }

        if (File.Exists(h))
        {
            return Attributes(new FileInfo(h));
        }

        E.LastError = ERROR_FILE_NOT_FOUND;
        return 0xFFFFFFFF;
    }

    public static bool AttrExCore(string w, uint d)
    {
        string h = E.Paths.ToHost(w);
        FileSystemInfo info = Directory.Exists(h) ? new DirectoryInfo(h) : new FileInfo(h);
        if (!info.Exists)
        {
            return FailB(ERROR_FILE_NOT_FOUND);
        }

        M.Write32(d, Attributes(info));
        M.Write64(d + 4, ToFileTime(info.CreationTimeUtc));
        M.Write64(d + 12, ToFileTime(info.LastAccessTimeUtc));
        M.Write64(d + 20, ToFileTime(info.LastWriteTimeUtc));
        long len = info is FileInfo fi ? fi.Length : 0;
        M.Write32(d + 28, (uint)(len >> 32));
        M.Write32(d + 32, (uint)len);
        return true;
    }

    // ------------------------------------------------------------------ exported functions

    [Export]
    public static bool CopyFileA(uint a, uint b, bool failIfExists) => CopyCore(A(a), A(b), failIfExists);

    [Export]
    public static bool CopyFileW(uint a, uint b, bool failIfExists) => CopyCore(U(a), U(b), failIfExists);

    [Export]
    public static bool CreateDirectoryA(uint p, uint sa) => CreateDirCore(A(p));

    [Export]
    public static bool CreateDirectoryW(uint p, uint sa) => CreateDirCore(U(p));

    [Export]
    public static bool CreateHardLinkA(uint a, uint b, uint sa) => CopyFileA(b, a, true);

    [Export]
    public static bool DeleteFileA(uint p) => DeleteFileCore(A(p));

    [Export]
    public static bool DeleteFileW(uint p) => DeleteFileCore(U(p));

    [Export]
    public static uint GetCompressedFileSizeA(uint p, uint high)
    {
        var fi = new FileInfo(E.Paths.ToHost(A(p)));
        if (high != 0)
        {
            M.Write32(high, 0);
        }

        return fi.Exists ? (uint)fi.Length : 0xFFFFFFFF;
    }

    [Export]
    public static bool GetDiskFreeSpaceA(uint root, uint spc, uint bps, uint freeC, uint totalC)
    {
        var d = new DriveInfo(E.Paths.CDrive);
        M.Write32(spc, 8);
        M.Write32(bps, 512);
        M.Write32(freeC, (uint)Math.Min(d.AvailableFreeSpace / 4096, 0x7FFFFFFF));
        M.Write32(totalC, (uint)Math.Min(d.TotalSize / 4096, 0x7FFFFFFF));
        return true;
    }

    [Export]
    public static bool GetDiskFreeSpaceExA(uint path, uint avail, uint total, uint free) => DiskFree(avail, total, free);

    [Export]
    public static bool GetDiskFreeSpaceExW(uint path, uint avail, uint total, uint free) => DiskFree(avail, total, free);

    [Export]
    public static uint GetDriveTypeA(uint root) => 3;

    [Export]
    public static uint GetDriveTypeW(uint root) => 3;

    [Export]
    public static uint GetFileAttributesA(uint p) => AttrCore(A(p));

    [Export]
    public static bool GetFileAttributesExA(uint p, uint level, uint data) => AttrExCore(A(p), data);

    [Export]
    public static bool GetFileAttributesExW(uint p, uint level, uint data) => AttrExCore(U(p), data);

    [Export]
    public static uint GetFileAttributesW(uint p) => AttrCore(U(p));

    [Export]
    public static uint GetLogicalDrives() => (1u << 2) | (1u << 25);

    [Export]
    public static bool GetVolumeInformationA(uint root, uint name, uint nameSize, uint serial, uint maxLen, uint flags, uint fsName, uint fsSize)
    {
        if (name != 0)
        {
            OutA("MACOS", name, nameSize);
        }

        if (serial != 0)
        {
            M.Write32(serial, 0x1234ABCD);
        }

        if (maxLen != 0)
        {
            M.Write32(maxLen, 255);
        }

        if (flags != 0)
        {
            M.Write32(flags, 0x3);
        }

        if (fsName != 0)
        {
            OutA("NTFS", fsName, fsSize);
        }

        return true;
    }

    [Export]
    public static bool GetVolumeInformationW(uint root, uint name, uint nameSize, uint serial, uint maxLen, uint flags, uint fsName, uint fsSize)
    {
        if (name != 0)
        {
            OutW("MACOS", name, nameSize);
        }

        if (serial != 0)
        {
            M.Write32(serial, 0x1234ABCD);
        }

        if (maxLen != 0)
        {
            M.Write32(maxLen, 255);
        }

        if (flags != 0)
        {
            M.Write32(flags, 0x3);
        }

        if (fsName != 0)
        {
            OutW("NTFS", fsName, fsSize);
        }

        return true;
    }

    [Export]
    public static bool MoveFileA(uint a, uint b) => MoveCore(A(a), A(b), 0);

    [Export]
    public static bool MoveFileExA(uint a, uint b, uint flags) => MoveCore(A(a), b == 0 ? null : A(b), flags);

    [Export]
    public static bool MoveFileExW(uint a, uint b, uint flags) => MoveCore(U(a), b == 0 ? null : U(b), flags);

    [Export]
    public static bool MoveFileW(uint a, uint b) => MoveCore(U(a), U(b), 0);

    [Export]
    public static bool RemoveDirectoryA(uint p) => RemoveDirCore(A(p));

    [Export]
    public static bool RemoveDirectoryW(uint p) => RemoveDirCore(U(p));

    [Export]
    public static bool SetFileAttributesA(uint p, uint attr) => true;

    [Export]
    public static bool SetFileAttributesW(uint p, uint attr) => true;
}
