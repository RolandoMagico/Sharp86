using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _get_osfhandle
{
    public static uint Call(int fd)
    {
        EnsureInit();
        if (fd == 0)
            return E.StdIn;
        if (fd == 1)
            return E.StdOut;
        if (fd == 2)
            return E.StdErr;
        if (!Fds.TryGetValue(fd, out var d))
        {
            SetErrno(9);
            return 0xFFFFFFFF;
        }

        return E.Handles.Add(new FileObject { Stream = d.Stream, HostPath = d.HostPath, Console = d.Console });
    }
}
