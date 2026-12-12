using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_wcstoui64"), Export("wcstoull")]
public static class _wcstoui64
{
    public static ulong Call(uint s, uint pEnd, int radix)
    {
        long v = ParseInteger(U(s), radix, out int n, true, out _);
        EndPtr(pEnd, s, n, 2);
        return (ulong)v;
    }
}
