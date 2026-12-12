using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _fstat32i64
{
    public static int Call(int fd, uint buf)
    {
        EnsureInit();
        return StatCore(null, Fds.GetValueOrDefault(fd), buf, 1);
    }
}
