using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class puts
{
    public static int Call(uint s)
    {
        var b = M.ReadBytes(s, M.StrLen(s));
        return FileWrite(StdoutFile, b) && FileWrite(StdoutFile, "\n"u8) ? 0 : EOF;
    }
}
