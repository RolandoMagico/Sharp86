using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetFileInformationByHandle
{
    public static bool Call(uint h, uint p)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f == null)
            return FailB(ERROR_INVALID_HANDLE);
        M.Fill(p, 0, 52);
        if (f.Console != null)
            return true;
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
}
