using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class modf
{
    public static double Call(double x, uint pInt)
    {
        double i = Math.Truncate(x);
        M.Write64(pInt, BitConverter.DoubleToUInt64Bits(i));
        return x - i;
    }
}
