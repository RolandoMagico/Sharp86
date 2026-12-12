using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _setmode
{
    public static int Call(int fd, int mode)
    {
        EnsureInit();
        if (!Fds.TryGetValue(fd, out var d))
            return -1;
        int old = d.Text ? 0x4000 : 0x8000;
        d.Text = (mode & 0x8000) == 0;
        return old;
    }
}
