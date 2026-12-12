using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetConsoleScreenBufferInfoEx
{
    public static bool Call(uint h, uint p)
    {
        M.Fill(p + 4, 0, M.Read32(p) - 4);
        return GetConsoleScreenBufferInfo.Call(h, p + 4);
    }
}
