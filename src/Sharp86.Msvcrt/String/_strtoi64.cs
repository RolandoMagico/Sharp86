using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_strtoi64"), Export("strtoll"), Export("strtoimax")]
public static class _strtoi64
{
    public static long Call(uint s, uint pEnd, int radix)
    {
        long v = ParseInteger(AnsiAt(s), radix, out int n, false, out _);
        EndPtr(pEnd, s, n, 1);
        return v;
    }
}
