using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class tmpfile
{
    public static uint Call()
    {
        string path = Path.GetTempFileName();
        var fd = new CrtFd
        {
            Stream = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None, 4096, FileOptions.DeleteOnClose),
            Text = false
        };
        return NewFile(NewFd(fd), IOREAD | IOWRT | IORW);
    }
}
