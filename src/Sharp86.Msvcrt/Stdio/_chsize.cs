using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _chsize
{
    public static int Call(int fd, int size)
    {
        Fds.GetValueOrDefault(fd)?.Stream?.SetLength(size);
        return 0;
    }
}
