using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class ungetc
{
    public static int Call(int c, uint f)
    {
        if (c == EOF || !Files.TryGetValue(f, out var e))
            return EOF;
        Files[f] = (e.fd, c & 0xFF);
        SetFlag(f, IOEOF, false);
        return c & 0xFF;
    }
}
