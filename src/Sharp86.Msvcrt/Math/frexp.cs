using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class frexp
{
    public static double Call(double x, uint pExp)
    {
        if (x == 0 || double.IsNaN(x) || double.IsInfinity(x))
        {
            M.Write32(pExp, 0);
            return x;
        }

        int e = Math.ILogB(x) + 1;
        M.Write32(pExp, (uint)e);
        return Math.ScaleB(x, -e);
    }
}
