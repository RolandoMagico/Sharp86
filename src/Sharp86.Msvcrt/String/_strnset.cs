using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _strnset
{
    public static uint Call(uint s, int c, uint n)
    {
        M.Fill(s, (byte)c, Math.Min(n, (uint)M.StrLen(s)));
        return s;
    }
}
