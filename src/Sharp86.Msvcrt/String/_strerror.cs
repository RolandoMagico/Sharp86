using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _strerror
{
    public static uint Call(uint msg)
    {
        uint b = StaticBuf("strerror", 256);
        string m = msg != 0 ? A(msg) + ": " : "";
        E.WriteAnsiString(b, m + ErrStr(GetErrno()) + "\n");
        return b;
    }
}
