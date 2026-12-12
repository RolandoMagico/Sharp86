using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class strtol
{
    public static int Call(uint s, uint pEnd, int radix)
    {
        long v = ParseInteger(AnsiAt(s), radix, out int n, false, out bool ovf);
        EndPtr(pEnd, s, n, 1);
        if (ovf || v > int.MaxValue || v < int.MinValue)
        {
            SetErrno(34);
            return v < 0 ? int.MinValue : int.MaxValue;
        }

        return (int)v;
    }
}
