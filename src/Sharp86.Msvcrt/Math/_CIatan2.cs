using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _CIatan2
{
    public static double Call()
    {
        double x = Pop(), y = Pop();
        return Math.Atan2(y, x);
    }
}
