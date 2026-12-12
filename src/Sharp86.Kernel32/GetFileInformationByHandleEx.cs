using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetFileInformationByHandleEx
{
    public static bool Call(uint h, uint cls, uint info, uint size)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f == null)
            return FailB(ERROR_INVALID_HANDLE);
        M.Fill(info, 0, size);
        if (cls == 1 && f.Stream != null) // FileStandardInfo
        {
            M.Write64(info, (ulong)f.Stream.Length);
            M.Write64(info + 8, (ulong)f.Stream.Length);
            M.Write32(info + 16, 1);
        }

        return true;
    }
}
