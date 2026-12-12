using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _ftoul
{
    public static ulong Call()
    {
        double v = Pop();
        return v <= 0 || double.IsNaN(v) ? 0 : (ulong)Math.Truncate(v);
    }
}
