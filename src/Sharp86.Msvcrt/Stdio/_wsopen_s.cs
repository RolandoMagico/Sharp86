using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _wsopen_s
{
    public static int Call(uint pfd, uint name, int flags, int share, int pmode)
    {
        int fd = OpenLow(U(name), flags);
        M.Write32(pfd, (uint)fd);
        return fd < 0 ? GetErrno() : 0;
    }
}
