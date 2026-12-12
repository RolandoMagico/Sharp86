using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetFileSize
{
    public static uint Call(uint h, uint pHigh)
    {
        var s = E.Handles.Get<FileObject>(h)?.Stream;
        if (s == null)
        {
            E.LastError = ERROR_INVALID_HANDLE;
            return 0xFFFFFFFF;
        }

        long len = s.Length;
        if (pHigh != 0)
            M.Write32(pHigh, (uint)(len >> 32));
        E.LastError = 0;
        return (uint)len;
    }
}
