using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetConsoleCursorInfo
{
    public static bool Call(uint h, uint p)
    {
        M.Write32(p, 25);
        M.Write32(p + 4, 1);
        return true;
    }
}
