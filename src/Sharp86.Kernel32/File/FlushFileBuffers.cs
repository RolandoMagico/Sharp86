using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class FlushFileBuffers
{
    public static bool Call(uint h)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f?.Console != null)
            E.Console.Flush();
        else
            f?.Stream?.Flush();
        return f != null || FailB(ERROR_INVALID_HANDLE);
    }
}
