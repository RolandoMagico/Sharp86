using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _fdopen
{
    public static uint Call(int fd, uint mode)
    {
        EnsureInit();
        if (!Fds.ContainsKey(fd))
            return 0;
        string m = M.ReadAnsi(mode);
        return NewFile(fd, m.StartsWith('r') && !m.Contains('+') ? IOREAD : IOWRT | IOREAD);
    }
}
