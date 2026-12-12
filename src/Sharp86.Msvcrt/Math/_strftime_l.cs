using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _strftime_l
{
    public static uint Call(uint buf, uint max, uint fmt, uint tm, uint loc) => strftime.Call(buf, max, fmt, tm);
}
