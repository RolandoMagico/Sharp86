using Sharp86.Core;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

// Rtl*Memory are exported by kernel32 as well
[Dll("kernel32.dll")]
public static class RtlZeroMemory
{
    public static void Call(uint dst, uint n) => M.Fill(dst, 0, n);
}
