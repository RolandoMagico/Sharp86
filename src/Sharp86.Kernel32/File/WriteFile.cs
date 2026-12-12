using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class WriteFile
{
    public static bool Call(uint h, uint buf, uint n, uint pWritten, uint overlapped)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f == null)
            return FailB(ERROR_INVALID_HANDLE);
        var data = M.ReadBytes(buf, (int)n);
        if (f.Console is ConsoleKind k)
            E.Console.Write(k == ConsoleKind.Err, data);
        else if (f.Stream != null)
        {
            try
            {
                f.Stream.Write(data);
            }
            catch (Exception ex) when (ex is IOException or NotSupportedException)
            {
                return FailB(ERROR_ACCESS_DENIED);
            }
        }
        else
            return FailB(ERROR_INVALID_HANDLE);
        if (pWritten != 0)
            M.Write32(pWritten, n);
        return true;
    }
}
