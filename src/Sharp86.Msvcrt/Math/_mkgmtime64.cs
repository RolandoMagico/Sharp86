using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
public static class _mkgmtime64
{
    public static long Call(uint tm) => new DateTimeOffset(DateTime.SpecifyKind(ReadTm(tm), DateTimeKind.Utc)).ToUnixTimeSeconds();
}
