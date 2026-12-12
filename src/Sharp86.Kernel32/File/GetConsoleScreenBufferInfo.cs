using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class GetConsoleScreenBufferInfo
{
    public static bool Call(uint h, uint p)
    {
        int w = 80, hgt = 25;
        try
        {
            if (!Console.IsOutputRedirected)
            {
                w = Console.WindowWidth;
                hgt = Console.WindowHeight;
            }
        }
        catch
        {
        }

        M.Write16(p, (ushort)w);
        M.Write16(p + 2, 9999);
        M.Write16(p + 4, 0);
        M.Write16(p + 6, 0);
        M.Write16(p + 8, E.Console.Attributes);
        M.Write16(p + 10, 0);
        M.Write16(p + 12, 0);
        M.Write16(p + 14, (ushort)(w - 1));
        M.Write16(p + 16, (ushort)(hgt - 1));
        M.Write16(p + 18, (ushort)w);
        M.Write16(p + 20, (ushort)hgt);
        return true;
    }
}
