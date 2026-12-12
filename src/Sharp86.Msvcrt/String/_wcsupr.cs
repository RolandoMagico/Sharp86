using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _wcsupr
{
    public static uint Call(uint s)
    {
        M.WriteUtf16(s, U(s).ToUpperInvariant());
        return s;
    }
}
