using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SetFileInformationByHandle
{
    public static bool Call(uint h, uint cls, uint info, uint size)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f == null)
            return FailB(ERROR_INVALID_HANDLE);
        if (cls == 4 && M.Read8(info) != 0)
            f.DeleteOnClose = true; // FileDispositionInfo
        if (cls == 6 && f.Stream != null)
            f.Stream.SetLength((long)M.Read64(info)); // FileEndOfFileInfo
        return true;
    }
}
