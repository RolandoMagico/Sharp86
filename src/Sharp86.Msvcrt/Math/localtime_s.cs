using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("localtime_s"), Export("_localtime32_s")]
public static class localtime_s
{
    public static int Call(uint tm, uint pt) => LocalTimeCore((int)M.Read32(pt), tm) != 0 ? 0 : 22;
}
