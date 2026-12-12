using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _wcsrev
{
    public static uint Call(uint s)
    {
        var a = U(s).ToCharArray();
        Array.Reverse(a);
        M.WriteUtf16(s, new string (a));
        return s;
    }
}
