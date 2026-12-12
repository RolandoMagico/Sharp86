using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _strrev
{
    public static uint Call(uint s)
    {
        var b = M.ReadBytes(s, M.StrLen(s));
        Array.Reverse(b);
        M.Write(s, b);
        return s;
    }
}
