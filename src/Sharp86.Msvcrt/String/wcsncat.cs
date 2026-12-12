using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wcsncat
{
    public static uint Call(uint d, uint s, uint n)
    {
        string t = U(s);
        if (t.Length > n)
            t = t[..(int)n];
        M.WriteUtf16(d + (uint)M.WcsLen(d) * 2, t);
        return d;
    }
}
