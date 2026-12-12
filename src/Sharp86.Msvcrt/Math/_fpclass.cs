using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _fpclass
{
    public static int Call(double x)
    {
        if (double.IsNaN(x))
            return 2;
        bool neg = double.IsNegative(x);
        if (double.IsInfinity(x))
            return neg ? 4 : 0x200;
        if (x == 0)
            return neg ? 0x20 : 0x40;
        if (double.IsSubnormal(x))
            return neg ? 0x10 : 0x80;
        return neg ? 8 : 0x100;
    }
}
