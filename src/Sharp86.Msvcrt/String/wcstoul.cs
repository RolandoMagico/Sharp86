using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class wcstoul
{
    public static uint Call(uint s, uint pEnd, int radix)
    {
        long v = ParseInteger(U(s), radix, out int n, true, out _);
        EndPtr(pEnd, s, n, 2);
        return (uint)v;
    }
}
