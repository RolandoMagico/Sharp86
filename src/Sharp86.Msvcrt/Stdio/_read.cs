using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _read
{
    public static int Call(int fd, uint buf, uint n)
    {
        EnsureInit();
        if (!Fds.TryGetValue(fd, out var d))
        {
            SetErrno(9);
            return -1;
        }

        var tmp = new byte[n];
        int got;
        if (d.Console != null)
            got = E.Console.Read(tmp, crlf: false);
        else
            got = d.Stream?.Read(tmp, 0, (int)n) ?? 0;
        M.Write(buf, tmp.AsSpan(0, got));
        return got;
    }
}
