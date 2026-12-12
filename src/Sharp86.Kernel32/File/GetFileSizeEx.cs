using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetFileSizeEx
{
    public static bool Call(uint h, uint p)
    {
        var s = E.Handles.Get<FileObject>(h)?.Stream;
        if (s == null)
            return FailB(ERROR_INVALID_HANDLE);
        M.Write64(p, (ulong)s.Length);
        return true;
    }
}
