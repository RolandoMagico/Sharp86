using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_atoi64"), Export("atoll")]
public static class _atoi64
{
    public static long Call(uint s) => ParseInteger(AnsiAt(s), 10, out _, false, out _);
}
