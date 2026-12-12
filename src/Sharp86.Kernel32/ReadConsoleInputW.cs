using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class ReadConsoleInputW
{
    public static bool Call(uint h, uint buf, uint n, uint pRead)
    {
        M.Write32(pRead, 0);
        return true;
    }
}
