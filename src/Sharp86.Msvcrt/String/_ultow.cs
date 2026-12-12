using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _ultow
{
    public static uint Call(uint v, uint buf, int radix)
    {
        M.WriteUtf16(buf, ToRadix(v, radix));
        return buf;
    }
}
