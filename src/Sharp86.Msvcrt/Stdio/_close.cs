using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _close
{
    public static int Call(int fd)
    {
        if (fd <= 2)
            return 0;
        if (!Fds.Remove(fd, out var d))
        {
            SetErrno(9);
            return -1;
        }

        d.Stream?.Dispose();
        return 0;
    }
}
