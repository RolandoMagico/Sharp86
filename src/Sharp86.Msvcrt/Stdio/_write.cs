using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _write
{
    public static int Call(int fd, uint buf, uint n)
    {
        EnsureInit();
        if (!Fds.TryGetValue(fd, out var d))
        {
            SetErrno(9);
            return -1;
        }

        return FdWrite(d, M.ReadBytes(buf, (int)n)) ? (int)n : -1;
    }
}
