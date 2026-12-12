using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("ldexp"), Export("scalbn"), Export("_scalb")]
public static class ldexp
{
    public static double Call(double x, int e) => Math.ScaleB(x, e);
}
