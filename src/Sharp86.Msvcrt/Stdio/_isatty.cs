using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _isatty
{
    public static int Call(int fd) => fd switch
    {
        0 => Console.IsInputRedirected ? 0 : 1,
        1 => Console.IsOutputRedirected ? 0 : 1,
        2 => Console.IsErrorRedirected ? 0 : 1,
        _ => Fds.GetValueOrDefault(fd)?.Console != null ? 1 : 0,
    };
}
