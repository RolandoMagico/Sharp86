using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _i64toa
{
    public static uint Call(long v, uint buf, int radix) => ItoaOut(radix == 10 && v < 0 ? "-" + ToRadix((ulong)-v, 10) : ToRadix((ulong)v, radix), buf);
}
