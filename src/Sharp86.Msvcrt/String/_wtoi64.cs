using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("_wtoi64"), Export("_wtoll")]
public static class _wtoi64
{
    public static long Call(uint s) => ParseInteger(U(s), 10, out _, false, out _);
}
