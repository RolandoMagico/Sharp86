using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class CloseHandle
{
    public static bool Call(uint h)
    {
        var o = E.Handles.Get(h);
        if (o is FileObject f && f.DeleteOnClose)
        {
            f.Stream?.Dispose();
            try
            {
                File.Delete(f.HostPath);
            }
            catch
            {
            }
        }

        if (h == 0xFFFFFFFF || h == 0xFFFFFFFE)
            return true;
        return E.Handles.Close(h) || FailB(ERROR_INVALID_HANDLE);
    }
}
