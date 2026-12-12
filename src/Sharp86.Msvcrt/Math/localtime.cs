using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("localtime"), Export("_localtime32")]
public static class localtime
{
    public static uint Call(uint pt) => LocalTimeCore((int)M.Read32(pt), 0);
}
