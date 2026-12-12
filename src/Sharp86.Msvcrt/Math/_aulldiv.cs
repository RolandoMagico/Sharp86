using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Stdcall]
public static class _aulldiv
{
    public static ulong Call(ulong a, ulong b) => b == 0 ? throw new GuestException(GuestException.IntDivideByZero, "Division by zero (_aulldiv)") : a / b;
}
