using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strtoul
{
    public static uint Call(uint s, uint pEnd, int radix)
    {
        long v = ParseInteger(AnsiAt(s), radix, out int n, true, out bool ovf);
        EndPtr(pEnd, s, n, 1);
        if (ovf || (v > uint.MaxValue && v > 0))
        {
            SetErrno(34);
            return uint.MaxValue;
        }

        return (uint)v;
    }
}
