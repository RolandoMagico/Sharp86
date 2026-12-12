using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetFileType
{
    public static uint Call(uint h)
    {
        var f = E.Handles.Get<FileObject>(h);
        if (f == null)
            return Fail(ERROR_INVALID_HANDLE);
        if (f.Console is ConsoleKind k)
        {
            bool redirected = k switch
            {
                ConsoleKind.In => Console.IsInputRedirected,
                ConsoleKind.Out => Console.IsOutputRedirected,
                _ => Console.IsErrorRedirected
            };
            return redirected ? 3u : 2u; // FILE_TYPE_PIPE / FILE_TYPE_CHAR
        }

        return 1; // FILE_TYPE_DISK
    }
}
