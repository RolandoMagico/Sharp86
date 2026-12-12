using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class ReadFile
{
    public static bool Call(uint h, uint buf, uint n, uint pRead, uint overlapped)
    {
        if (pRead != 0)
            M.Write32(pRead, 0);
        var f = E.Handles.Get<FileObject>(h);
        if (f == null)
            return FailB(ERROR_INVALID_HANDLE);
        int got;
        var tmp = new byte[n];
        if (f.Console != null)
            got = E.Console.Read(tmp);
        else if (f.Stream != null)
        {
            try
            {
                got = f.Stream.Read(tmp, 0, (int)n);
            }
            catch (Exception ex) when (ex is IOException or NotSupportedException)
            {
                return FailB(ERROR_ACCESS_DENIED);
            }
        }
        else
            return FailB(ERROR_INVALID_HANDLE);
        M.Write(buf, tmp.AsSpan(0, got));
        if (pRead != 0)
            M.Write32(pRead, (uint)got);
        return true;
    }
}
