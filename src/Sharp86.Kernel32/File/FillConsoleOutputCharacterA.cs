using System.Text;
using Sharp86.Runtime;
using static Sharp86.Api.W;
using static Sharp86.Kernel32.Kernel32Shared;

namespace Sharp86.Kernel32;

[Dll("kernel32.dll")]
public static class FillConsoleOutputCharacterA
{
    public static bool Call(uint h, uint ch, uint len, uint coord, uint pWritten)
    {
        if (coord == 0 && len >= 80 * 20 && (byte)ch == ' ' && !Console.IsOutputRedirected)
            E.Console.WriteText(false, "\u001b[2J\u001b[H");
        if (pWritten != 0)
            M.Write32(pWritten, len);
        return true;
    }
}
