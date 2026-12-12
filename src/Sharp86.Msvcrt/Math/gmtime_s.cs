using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("gmtime_s"), Export("_gmtime32_s")]
public static class gmtime_s
{
    public static int Call(uint tm, uint pt) => GmTimeCore((int)M.Read32(pt), tm) != 0 ? 0 : 22;
}
