using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

// _ftol: ST0 -> EDX:EAX (truncated)
[Dll("msvcrt.dll", Cdecl = true)]
[Export("_ftol"), Export("_ftol2"), Export("_ftol2_sse")]
public static class _ftol
{
    public static long Call()
    {
        double v = Pop();
        return double.IsNaN(v) || v >= 9.2233720368547758E18 || v < -9.2233720368547758E18 ? long.MinValue : (long)Math.Truncate(v);
    }
}
