using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class FillConsoleOutputAttribute
{
    public static bool Call(uint h, uint attr, uint len, uint coord, uint pWritten)
    {
        if (pWritten != 0)
            M.Write32(pWritten, len);
        return true;
    }
}
