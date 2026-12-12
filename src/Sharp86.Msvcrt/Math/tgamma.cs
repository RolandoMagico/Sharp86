using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class tgamma
{
    public static double Call(double x) => Math.Exp(lgamma.Call(x)) * (x < 0 && Math.Floor(-x) % 2 == 0 ? -1 : 1);
}
