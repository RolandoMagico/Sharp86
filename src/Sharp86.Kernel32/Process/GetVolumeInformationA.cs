using System.Diagnostics;
using Sharp86.Cpu;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetVolumeInformationA
{
    public static bool Call(uint root, uint name, uint nameSize, uint serial, uint maxLen, uint flags, uint fsName, uint fsSize)
    {
        if (name != 0)
            OutA("MACOS", name, nameSize);
        if (serial != 0)
            M.Write32(serial, 0x1234ABCD);
        if (maxLen != 0)
            M.Write32(maxLen, 255);
        if (flags != 0)
            M.Write32(flags, 0x3);
        if (fsName != 0)
            OutA("NTFS", fsName, fsSize);
        return true;
    }
}
