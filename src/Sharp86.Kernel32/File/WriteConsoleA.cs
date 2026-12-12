using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class WriteConsoleA
{
    public static bool Call(uint h, uint buf, uint n, uint pWritten, uint res)
    {
        var f = E.Handles.Get<FileObject>(h);
        E.Console.Write(f?.Console == ConsoleKind.Err, M.ReadBytes(buf, (int)n));
        if (pWritten != 0)
            M.Write32(pWritten, n);
        return true;
    }
}
