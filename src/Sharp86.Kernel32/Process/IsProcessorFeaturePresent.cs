using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class IsProcessorFeaturePresent
{
    public static bool Call(uint feature) => feature is 2 or 6 or 7 or 8 or 10 or 12 or 17 or 23;
}
