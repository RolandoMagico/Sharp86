using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

// float variants (UCRT)
[Dll("msvcrt.dll", Cdecl = true)]
public static class sinf
{
    public static float Call(float x) => MathF.Sin(x);
}
