using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class K32GetProcessMemoryInfo
{
    public static bool Call(uint proc, uint p, uint size)
    {
        M.Fill(p, 0, size);
        M.Write32(p, size);
        return true;
    }
}
