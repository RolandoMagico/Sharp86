using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _filelengthi64
{
    public static long Call(int fd) => Fds.GetValueOrDefault(fd)?.Stream?.Length ?? -1;
}
