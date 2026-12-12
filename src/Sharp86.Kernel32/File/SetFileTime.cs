using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SetFileTime
{
    public static bool Call(uint h, uint c, uint a, uint w)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f == null)
            return FailB(ERROR_INVALID_HANDLE);
        try
        {
            if (w != 0)
                File.SetLastWriteTimeUtc(f.HostPath, FromFileTime(M.Read64(w)));
        }
        catch
        {
        }

        return true;
    }
}
