using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SetFilePointerEx
{
    public static bool Call(uint h, long dist, uint pNew, uint method)
    {
        var s = E.Handles.Get<FileObject>(h)?.Stream;
        if (s == null)
            return FailB(ERROR_INVALID_HANDLE);
        long pos = s.Seek(dist, (SeekOrigin)method);
        if (pNew != 0)
            M.Write64(pNew, (ulong)pos);
        return true;
    }
}
