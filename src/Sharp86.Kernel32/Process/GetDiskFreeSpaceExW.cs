using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetDiskFreeSpaceExW
{
    public static bool Call(uint path, uint avail, uint total, uint free) => DiskFree(avail, total, free);
}
