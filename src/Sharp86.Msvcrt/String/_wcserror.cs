using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _wcserror
{
    public static uint Call(int e)
    {
        uint b = StaticBuf("wcserror", 256);
        M.WriteUtf16(b, ErrStr(e));
        return b;
    }
}
