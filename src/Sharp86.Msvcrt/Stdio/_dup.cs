using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _dup
{
    public static int Call(int fd)
    {
        EnsureInit();
        return Fds.TryGetValue(fd, out var d) ? NewFd(d) : -1;
    }
}
