using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetConsoleMode
{
    public static bool Call(uint h, uint p)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f?.Console == null)
            return FailB(ERROR_INVALID_HANDLE);
        M.Write32(p, f.Console == ConsoleKind.In ? 0x1F7u : 0x7u);
        return true;
    }
}
