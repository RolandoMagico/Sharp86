using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_wcstoi64"), Export("wcstoll")]
public static class _wcstoi64
{
    public static long Call(uint s, uint pEnd, int radix)
    {
        long v = ParseInteger(U(s), radix, out int n, false, out _);
        EndPtr(pEnd, s, n, 2);
        return v;
    }
}
