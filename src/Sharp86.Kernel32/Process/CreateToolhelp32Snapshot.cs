using Sharp86.Loader;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

/// <summary>Takes a snapshot of processes, threads and modules (this program, explorer.exe and System).</summary>
[Dll("kernel32.dll")]
public static class CreateToolhelp32Snapshot
{
    public static uint Call(uint flags, uint pid) => CreateSnapshotCore(flags, pid);
}
