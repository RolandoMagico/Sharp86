using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SetFilePointer
{
    public static uint Call(uint h, int dist, uint pHigh, uint method)
    {
        var s = E.Handles.Get<FileObject>(h)?.Stream;
        if (s == null)
        {
            E.LastError = ERROR_INVALID_HANDLE;
            return 0xFFFFFFFF;
        }

        long off = pHigh != 0 ? ((long)(int)M.Read32(pHigh) << 32) | (uint)dist : dist;
        long pos = s.Seek(off, (SeekOrigin)method);
        if (pHigh != 0)
            M.Write32(pHigh, (uint)(pos >> 32));
        E.LastError = 0;
        return (uint)pos;
    }
}
