using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("hypot"), Export("_hypot")]
public static class hypot
{
    public static double Call(double x, double y) => Math.Sqrt(x * x + y * y);
}
