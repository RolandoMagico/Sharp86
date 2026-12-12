using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class freopen
{
    public static uint Call(uint name, uint mode, uint f)
    {
        var fd = OpenFd(A(name), M.ReadAnsi(mode));
        if (fd == null)
            return 0;
        if (Files.TryGetValue(f, out var e))
        {
            Fds.GetValueOrDefault(e.fd)?.Stream?.Dispose();
            Fds[e.fd] = fd;
            Files[f] = (e.fd, -1);
        }

        M.Write32(f + 12, M.ReadAnsi(mode).StartsWith('r') ? IOREAD : IOWRT);
        return f;
    }
}
