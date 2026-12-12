using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetDiskFreeSpaceA
{
    public static bool Call(uint root, uint spc, uint bps, uint freeC, uint totalC)
    {
        var d = new DriveInfo(E.Paths.CDrive);
        M.Write32(spc, 8);
        M.Write32(bps, 512);
        M.Write32(freeC, (uint)Math.Min(d.AvailableFreeSpace / 4096, 0x7FFFFFFF));
        M.Write32(totalC, (uint)Math.Min(d.TotalSize / 4096, 0x7FFFFFFF));
        return true;
    }
}
