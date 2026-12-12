using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_strtoui64"), Export("strtoull"), Export("strtoumax")]
public static class _strtoui64
{
    public static ulong Call(uint s, uint pEnd, int radix)
    {
        long v = ParseInteger(AnsiAt(s), radix, out int n, true, out _);
        EndPtr(pEnd, s, n, 1);
        return (ulong)v;
    }
}
