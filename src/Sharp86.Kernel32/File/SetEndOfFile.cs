using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class SetEndOfFile
{
    public static bool Call(uint h)
    {
        var s = E.Handles.Get<FileObject>(h)?.Stream;
        if (s == null)
            return FailB(ERROR_INVALID_HANDLE);
        s.SetLength(s.Position);
        return true;
    }
}
