using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _strtod_l
{
    public static double Call(uint s, uint pEnd, uint loc) => strtod.Call(s, pEnd);
}
