using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _itow
{
    public static uint Call(int v, uint buf, int radix)
    {
        M.WriteUtf16(buf, radix == 10 && v < 0 ? "-" + ToRadix((ulong)-(long)v, 10) : ToRadix((uint)v, radix));
        return buf;
    }
}
