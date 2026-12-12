using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_wcsdup"), Export("wcsdup")]
public static class _wcsdup
{
    public static uint Call(uint s)
    {
        string t = U(s);
        uint p = malloc.Call((uint)(t.Length + 1) * 2);
        M.WriteUtf16(p, t);
        return p;
    }
}
