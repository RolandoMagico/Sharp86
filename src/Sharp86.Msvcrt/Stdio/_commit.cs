using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _commit
{
    public static int Call(int fd)
    {
        Fds.GetValueOrDefault(fd)?.Stream?.Flush();
        return 0;
    }
}
