using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _dclass
{
    public static int Call(double x) => double.IsNaN(x) ? 2 : double.IsInfinity(x) ? 1 : x == 0 ? 0 : double.IsSubnormal(x) ? -2 : -1;
}
