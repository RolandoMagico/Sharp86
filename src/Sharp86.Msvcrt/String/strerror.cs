using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strerror
{
    public static uint Call(int e)
    {
        uint b = StaticBuf("strerror", 128);
        E.WriteAnsiString(b, ErrStr(e));
        return b;
    }
}
