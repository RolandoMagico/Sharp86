using System.Globalization;
using System.Text;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Msvcrt.MsvcrtShared;

namespace Sharp86.Msvcrt;

// 64-bit arithmetic helpers of the MSVC compiler (stdcall)
[Dll("msvcrt.dll", Cdecl = true)]
[Stdcall]
public static class _allmul
{
    public static long Call(long a, long b) => unchecked(a * b);
}
