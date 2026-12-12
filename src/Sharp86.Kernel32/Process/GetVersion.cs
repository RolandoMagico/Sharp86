using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetVersion
{
    public static uint Call() => ((uint)E.Options.WindowsVersion.Build << 16) | ((uint)E.Options.WindowsVersion.Minor << 8) | (uint)E.Options.WindowsVersion.Major;
}
