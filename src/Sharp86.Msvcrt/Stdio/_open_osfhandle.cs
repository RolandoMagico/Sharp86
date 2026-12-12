using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _open_osfhandle
{
    public static int Call(uint h, int flags)
    {
        EnsureInit();
        var fo = E.Handles.Get<FileObject>(h);
        if (fo == null)
            return -1;
        if (h == E.StdOut)
            return 1;
        if (h == E.StdErr)
            return 2;
        if (h == E.StdIn)
            return 0;
        return NewFd(new CrtFd { Stream = fo.Stream, Console = fo.Console, HostPath = fo.HostPath, Text = (flags & 0x8000) == 0 });
    }
}
