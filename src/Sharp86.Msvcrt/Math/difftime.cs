using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

[Dll("msvcrt.dll", Cdecl = true)]
[Export("difftime"), Export("_difftime32")]
public static class difftime
{
    public static double Call(int a, int b) => a - (double)b;
}
