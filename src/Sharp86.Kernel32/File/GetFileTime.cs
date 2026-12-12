using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetFileTime
{
    public static bool Call(uint h, uint c, uint a, uint w)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f == null || string.IsNullOrEmpty(f.HostPath))
            return FailB(ERROR_INVALID_HANDLE);
        var info = new FileInfo(f.HostPath);
        if (c != 0)
            M.Write64(c, ToFileTime(info.CreationTimeUtc));
        if (a != 0)
            M.Write64(a, ToFileTime(info.LastAccessTimeUtc));
        if (w != 0)
            M.Write64(w, ToFileTime(info.LastWriteTimeUtc));
        return true;
    }
}
