using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("div"), Export("ldiv")]
public static class div
{
    public static long Call(int a, int b) => (uint)(a / b) | ((long)(uint)(a % b) << 32);
}
