using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class WriteConsoleOutputCharacterW
{
    public static bool Call(uint h, uint s, uint n, uint coord, uint pW)
    {
        if (pW != 0)
            M.Write32(pW, n);
        return true;
    }
}
