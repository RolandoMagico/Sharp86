using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetTickCount64
{
    public static ulong Call() => (ulong)(Environment.TickCount64 - BootTicks + 3_600_000);
}
